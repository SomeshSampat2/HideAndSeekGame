using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChromaHide
{
    /// <summary>
    /// Footstep surface for a world position: room floor material first, then the rugs that
    /// sit on top of it.
    /// </summary>
    public static class Surfaces
    {
        public static string At(float x, float z)
        {
            if (x > -12.6f && x < -10.4f && z > -9.25f && z < 6.25f) return "rug";
            if (x > -14.5f && x < -8.5f && z > -20.1f && z < -12.7f) return "rug";
            if (x > 8.7f && x < 14.3f && z > -12.7f && z < -6.3f) return "rug";
            if (x > 9.1f && x < 14.3f && z > -3.6f && z < 2.0f) return "rug";
            if (x > -3.1f && x < 3.1f && z > 3.5f && z < 7.7f) return "rug";

            if (x >= -8f && x <= 8f)
            {
                if (z >= -12f && z <= 2f) return "marble";
                if (z >= 2f && z <= 9f) return "marble";
                return "wood";
            }
            if (x < -8f)
            {
                if (z >= -12f && z <= 8f) return "marble";
                return "wood";
            }
            return "wood";
        }
    }

    public class RoomDef
    {        public string Name;
        public string Label;
        public float X1, X2, Z1, Z2;
        public float Height;
        public string Wall;
        public string Floor;

        public RoomDef(string name, string label, float x1, float x2, float z1, float z2, float h, string wall, string floor)
        {
            Name = name;
            Label = label;
            X1 = x1;
            X2 = x2;
            Z1 = z1;
            Z2 = z2;
            Height = h;
            Wall = wall;
            Floor = floor;
        }

        public float CenterX => (X1 + X2) * 0.5f;
        public float CenterZ => (Z1 + Z2) * 0.5f;
    }

    public class Opening
    {
        public float Start, End, Bottom, Top;
        public string Kind;

        public Opening(float start, float end, float bottom, float top, string kind)
        {
            Start = start;
            End = end;
            Bottom = bottom;
            Top = top;
            Kind = kind;
        }
    }

    public class Mansion : ILevelWorld
    {
        public readonly List<RoomDef> Rooms = new List<RoomDef>();
        public readonly Builder Builder;
        public readonly List<BoxCollider3D> Colliders;
        public NavGrid Nav;
        public Vector3 PlayerSpawn = new Vector3(0f, 0f, -3.2f);
        public Vector3 SeekerSpawn = new Vector3(0f, 0f, 7.0f);
        public Vector3 HunterSpawn = new Vector3(0f, 0f, 4.6f);
        public readonly List<Vector3> Waypoints = new List<Vector3>();
        public Transform Root;

        private readonly MaterialLibrary m;
        private readonly Dictionary<string, Dictionary<string, List<Opening>>> openings;
        private readonly List<GameObject> balloonRoots = new List<GameObject>();
        private GameObject barrier;
        private BoxCollider3D barrierCollider;
        private readonly List<Light> fireLights = new List<Light>();
        private readonly List<float> fireBase = new List<float>();
        private readonly List<ParticleSystem> dust = new List<ParticleSystem>();
        private readonly List<GameObject> shafts = new List<GameObject>();
        private Light moon;
        private Light spot;
        private readonly List<Light> pointLights = new List<Light>();
        private readonly List<Light> shadowSpots = new List<Light>();
        private float time;

        private static readonly HiderPlan[] LevelPlans =
        {
            new HiderPlan(new Vector2(-11.5f, -16.5f), new HidingSpot(-10.5f, -19.3f, 0f, PoseName.Curl)),
            new HiderPlan(new Vector2(9.2f, -9f), new HidingSpot(13.8f, -13.4f, 0f, PoseName.Curl)),
            new HiderPlan(new Vector2(10.8f, 2f), new HidingSpot(14f, -4.3f, 0f, PoseName.Curl))
        };

        private static readonly HidingSpot[] LevelAltSpots =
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

        public Mansion(MaterialLibrary materials, Transform root)
        {
            m = materials;
            Root = root;
            Builder = new Builder(root, materials);
            Colliders = Builder.Colliders;

            Rooms.Add(new RoomDef("ballroom", "The Grand Ballroom", -8f, 8f, -12f, 2f, 7.5f, "wood", "marble"));
            Rooms.Add(new RoomDef("hallway", "The Green Hall", -15f, -8f, -12f, 8f, 3.9f, "wallpaper", "checker"));
            Rooms.Add(new RoomDef("library", "The Library", -15f, -8f, -21f, -12f, 4.5f, "wood", "parquet"));
            Rooms.Add(new RoomDef("dining", "The Dining Room", 8f, 15f, -14f, -5f, 4.6f, "wallpaper", "parquet"));
            Rooms.Add(new RoomDef("parlor", "The Blue Parlor", 8f, 15f, -5f, 4f, 4.3f, "wallpaper", "oak"));
            Rooms.Add(new RoomDef("foyer", "The Entrance Hall", -8f, 8f, 2f, 9f, 5.0f, "plaster", "checker"));

            openings = new Dictionary<string, Dictionary<string, List<Opening>>>
            {
                ["ballroom"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(-9.5f, -7.5f, 0f, 2.95f, "arch"), new Opening(-1f, 1f, 0f, 2.95f, "arch") },
                    ["e"] = new List<Opening> { new Opening(-10f, -8f, 0f, 2.95f, "arch"), new Opening(-2f, 0f, 0f, 2.95f, "arch") },
                    ["n"] = new List<Opening>
                    {
                        new Opening(-5.5f, -3.5f, 3.2f, 6.6f, "window"), new Opening(-1f, 1f, 3.2f, 6.6f, "window"),
                        new Opening(3.5f, 5.5f, 3.2f, 6.6f, "window")
                    },
                    ["s"] = new List<Opening> { new Opening(-3.2f, 3.2f, 0f, 4f, "arch") }
                },
                ["hallway"] = new Dictionary<string, List<Opening>>
                {
                    ["e"] = new List<Opening>
                    {
                        new Opening(-9.5f, -7.5f, 0f, 2.95f, "arch"), new Opening(-1f, 1f, 0f, 2.95f, "arch"),
                        new Opening(4f, 6f, 0f, 2.95f, "arch")
                    },
                    ["n"] = new List<Opening> { new Opening(-13f, -10f, 0f, 3f, "arch") },
                    ["w"] = new List<Opening>
                    {
                        new Opening(-8f, -6f, 0.9f, 3.2f, "window"), new Opening(-2f, 0f, 0.9f, 3.2f, "window"),
                        new Opening(3f, 5f, 0.9f, 3.2f, "window")
                    },
                    ["s"] = new List<Opening> { new Opening(-13f, -10f, 0.9f, 3.2f, "window") }
                },
                ["library"] = new Dictionary<string, List<Opening>>
                {
                    ["s"] = new List<Opening> { new Opening(-13f, -10f, 0f, 3f, "arch") },
                    ["w"] = new List<Opening> { new Opening(-19f, -17f, 1f, 3.6f, "window"), new Opening(-15f, -13.5f, 1f, 3.6f, "window") },
                    ["n"] = new List<Opening> { new Opening(-13f, -10f, 1f, 3.6f, "window") }
                },
                ["dining"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(-10f, -8f, 0f, 2.95f, "arch") },
                    ["s"] = new List<Opening> { new Opening(10.5f, 12.5f, 0f, 2.95f, "arch") },
                    ["n"] = new List<Opening> { new Opening(10f, 13f, 1f, 3.4f, "window") },
                    ["e"] = new List<Opening> { new Opening(-12f, -10f, 1f, 3.4f, "window") }
                },
                ["parlor"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(-2f, 0f, 0f, 2.95f, "arch"), new Opening(2.4f, 3.6f, 0f, 2.95f, "arch") },
                    ["n"] = new List<Opening> { new Opening(10.5f, 12.5f, 0f, 2.95f, "arch") },
                    ["e"] = new List<Opening> { new Opening(0f, 2f, 1f, 3.4f, "window") },
                    ["s"] = new List<Opening> { new Opening(10f, 13f, 1f, 3.4f, "window") }
                },
                ["foyer"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(4f, 6f, 0f, 2.95f, "arch") },
                    ["e"] = new List<Opening> { new Opening(2.4f, 3.6f, 0f, 2.95f, "arch") },
                    ["n"] = new List<Opening> { new Opening(-3.2f, 3.2f, 0f, 4f, "arch") },
                    ["s"] = new List<Opening>
                    {
                        new Opening(-1.8f, 1.8f, 0f, 3.2f, "door"), new Opening(-6f, -3f, 1f, 3.6f, "window"),
                        new Opening(3f, 6f, 1f, 3.6f, "window")
                    }
                }
            };
        }

        public void Build()
        {
            foreach (RoomDef room in Rooms) BuildFloor(room);
            foreach (RoomDef room in Rooms) BuildWalls(room);
            foreach (RoomDef room in Rooms) BuildCeiling(room);

            // Ballroom inlay and border
            MeshBuilder inlay = Builder.Batch(m.MarbleInlay);
            inlay.Cylinder(new Vector3(0f, 0.014f, -4.5f), 2.15f, 2.15f, 0.02f, 48, 0.25f, Color.white);
            MeshBuilder dark = Builder.Batch(m.MarbleDark);
            dark.Cylinder(new Vector3(0f, 0.012f, -4.5f), 2.45f, 2.45f, 0.015f, 48, 0.25f, m.BaseColor(m.MarbleDark));
            MeshBuilder goldRing = Builder.Batch(m.Gold);
            goldRing.Torus(new Vector3(0f, 0.026f, -4.5f), 2.31f, 0.014f, 48, 6, m.BaseColor(m.Gold));
            goldRing.Torus(new Vector3(0f, 0.026f, -4.5f), 0.52f, 0.012f, 32, 6, m.BaseColor(m.Gold));
            Box(m.MarbleDark, new Vector3(0f, 0.012f, 1.72f), new Vector3(15.4f, 0.02f, 0.36f));
            Box(m.MarbleDark, new Vector3(0f, 0.012f, -11.72f), new Vector3(15.4f, 0.02f, 0.36f));
            Box(m.MarbleDark, new Vector3(-7.72f, 0.012f, -5f), new Vector3(0.36f, 0.02f, 13.8f));
            Box(m.MarbleDark, new Vector3(7.72f, 0.012f, -5f), new Vector3(0.36f, 0.02f, 13.8f));

            BuildBallroomDetails();
            BuildHallwayDetails();
            BuildLibraryDetails();
            BuildDiningDetails();
            BuildParlorDetails();
            BuildFoyerDetails();
            BuildBarrier();
            BuildLights();
            BuildDust();
            BuildShafts();
            BuildWaypoints();
            BuildWindows();

            List<GameObject> staticObjects = Builder.BuildStatic();

            List<NavGrid.Rect2> rects = new List<NavGrid.Rect2>();
            foreach (RoomDef room in Rooms) rects.Add(new NavGrid.Rect2(room.X1, room.X2, room.Z1, room.Z2));
            Nav = new NavGrid(-15.3f, 15.3f, -21.3f, 9.3f, rects, Colliders, 0.31f, 1.7f);

            foreach (GameObject go in Builder.Dynamic)
            {
                if (go.name == "Balloons") balloonRoots.Add(go);
            }
        }

        private void Box(Material material, Vector3 center, Vector3 size, float uv = 1f)
        {
            Builder.Box(material, center, size, uv);
        }

        private void BuildFloor(RoomDef room)
        {
            Material mat;
            float uv;
            switch (room.Floor)
            {
                case "checker": mat = m.MarbleChecker; uv = 6.4f; break;
                case "parquet": mat = m.WoodFloor; uv = 2.4f; break;
                case "oak": mat = m.WoodOak; uv = 2.2f; break;
                default: mat = m.MarbleCream; uv = 4f; break;
            }
            float w = room.X2 - room.X1;
            float d = room.Z2 - room.Z1;
            Box(mat, new Vector3(room.CenterX, -0.06f, room.CenterZ), new Vector3(w, 0.12f, d), uv);
            float border = 0.22f;
            Box(m.MarbleDark, new Vector3(room.CenterX, 0.005f, room.Z1 + border * 0.5f), new Vector3(w, 0.02f, border), 1f);
            Box(m.MarbleDark, new Vector3(room.CenterX, 0.005f, room.Z2 - border * 0.5f), new Vector3(w, 0.02f, border), 1f);
            Box(m.MarbleDark, new Vector3(room.X1 + border * 0.5f, 0.005f, room.CenterZ), new Vector3(border, 0.02f, d), 1f);
            Box(m.MarbleDark, new Vector3(room.X2 - border * 0.5f, 0.005f, room.CenterZ), new Vector3(border, 0.02f, d), 1f);

            // inner picture-frame border, in the floor's own material family
            float inset = 0.72f;
            float line = 0.075f;
            Material trimMat = room.Floor == "parquet" || room.Floor == "oak" ? m.WoodDark : m.MarbleDark;
            float iw = w - inset * 2f;
            float id = d - inset * 2f;
            if (iw > 1f && id > 1f)
            {
                Box(trimMat, new Vector3(room.CenterX, 0.006f, room.Z1 + inset), new Vector3(iw, 0.016f, line), 0.8f);
                Box(trimMat, new Vector3(room.CenterX, 0.006f, room.Z2 - inset), new Vector3(iw, 0.016f, line), 0.8f);
                Box(trimMat, new Vector3(room.X1 + inset, 0.006f, room.CenterZ), new Vector3(line, 0.016f, id), 0.8f);
                Box(trimMat, new Vector3(room.X2 - inset, 0.006f, room.CenterZ), new Vector3(line, 0.016f, id), 0.8f);
                if (room.Name == "ballroom" || room.Name == "foyer" || room.Name == "dining")
                {
                    foreach (float sx in new[] { -1f, 1f })
                    foreach (float sz in new[] { -1f, 1f })
                        Box(m.Gold, new Vector3(room.CenterX + sx * iw * 0.5f, 0.008f, room.CenterZ + sz * id * 0.5f), new Vector3(0.26f, 0.018f, 0.26f), 0.8f);
                }
            }

            if (room.Name == "foyer")
            {
                MeshBuilder inlay = Builder.Batch(m.MarbleInlay);
                inlay.Cylinder(new Vector3(0f, 0.014f, 2.75f), 1.05f, 1.05f, 0.02f, 40, 0.25f, Color.white);
                MeshBuilder ring = Builder.Batch(m.Gold);
                ring.Torus(new Vector3(0f, 0.022f, 2.75f), 1.08f, 0.012f, 40, 6, m.BaseColor(m.Gold));
            }
            else if (room.Name == "hallway")
            {
                Box(m.Gold, new Vector3(-10.15f, 0.004f, -2f), new Vector3(0.035f, 0.008f, 17.4f), 0.8f);
                Box(m.Gold, new Vector3(-12.85f, 0.004f, -2f), new Vector3(0.035f, 0.008f, 17.4f), 0.8f);
            }
        }

        private void BuildCeiling(RoomDef room)
        {
            float w = room.X2 - room.X1;
            float d = room.Z2 - room.Z1;
            Box(m.CeilingCream, new Vector3(room.CenterX, room.Height + 0.06f, room.CenterZ), new Vector3(w, 0.12f, d), 1.2f);

            // tray ceiling: a warm plaster band around the perimeter with a gold bead
            float band = 0.55f;
            float by = room.Height - 0.035f;
            Box(m.PlasterWarm, new Vector3(room.CenterX, by, room.Z1 + band * 0.5f), new Vector3(w, 0.07f, band), 1.2f);
            Box(m.PlasterWarm, new Vector3(room.CenterX, by, room.Z2 - band * 0.5f), new Vector3(w, 0.07f, band), 1.2f);
            Box(m.PlasterWarm, new Vector3(room.X1 + band * 0.5f, by, room.CenterZ), new Vector3(band, 0.07f, d - band * 2f), 1.2f);
            Box(m.PlasterWarm, new Vector3(room.X2 - band * 0.5f, by, room.CenterZ), new Vector3(band, 0.07f, d - band * 2f), 1.2f);
            Box(m.Gold, new Vector3(room.CenterX, by - 0.04f, room.Z1 + band), new Vector3(w - band * 2f, 0.025f, 0.04f), 0.8f);
            Box(m.Gold, new Vector3(room.CenterX, by - 0.04f, room.Z2 - band), new Vector3(w - band * 2f, 0.025f, 0.04f), 0.8f);
            Box(m.Gold, new Vector3(room.X1 + band, by - 0.04f, room.CenterZ), new Vector3(0.04f, 0.025f, d - band * 2f), 0.8f);
            Box(m.Gold, new Vector3(room.X2 - band, by - 0.04f, room.CenterZ), new Vector3(0.04f, 0.025f, d - band * 2f), 0.8f);

            if (room.Name == "ballroom")
            {
                foreach (float z in new[] { -10.6f, -7.6f, -4.6f, -1.6f, 1.4f })
                {
                    Box(m.WoodDark, new Vector3(room.CenterX, room.Height - 0.16f, z), new Vector3(w, 0.32f, 0.26f), 1.2f);
                }
                foreach (float x in new[] { -5.6f, 0f, 5.6f })
                {
                    Box(m.WoodDark, new Vector3(x, room.Height - 0.17f, room.CenterZ), new Vector3(0.26f, 0.34f, d), 1.2f);
                }
                // recessed cream coffers between the beams with a gold bead
                foreach (float x in new[] { -2.8f, 2.8f })
                foreach (float z in new[] { -9.1f, -6.1f, -3.1f, -0.1f })
                {
                    Box(m.PlasterWarm, new Vector3(x, room.Height - 0.045f, z), new Vector3(5.1f, 0.03f, 2.6f), 1.2f);
                    Box(m.Gold, new Vector3(x, room.Height - 0.07f, z + 1.28f), new Vector3(5.1f, 0.02f, 0.03f), 0.8f);
                    Box(m.Gold, new Vector3(x, room.Height - 0.07f, z - 1.28f), new Vector3(5.1f, 0.02f, 0.03f), 0.8f);
                    Box(m.Gold, new Vector3(x + 2.53f, room.Height - 0.07f, z), new Vector3(0.03f, 0.02f, 2.6f), 0.8f);
                    Box(m.Gold, new Vector3(x - 2.53f, room.Height - 0.07f, z), new Vector3(0.03f, 0.02f, 2.6f), 0.8f);
                }
                foreach (Vector2 p in new[] { new Vector2(0f, -10.6f), new Vector2(0f, -7.6f), new Vector2(0f, -4.6f), new Vector2(0f, -1.6f), new Vector2(-5.6f, -7.6f), new Vector2(5.6f, -7.6f) })
                {
                    MeshBuilder gold = Builder.Batch(m.Gold);
                    gold.Cylinder(new Vector3(p.x, room.Height - 0.34f, p.y), 0.16f, 0.16f, 0.05f, 16, 1f, m.BaseColor(m.Gold));
                }
                CeilingRose(0f, room.Height - 0.36f, -6.2f, 0.5f);
            }
            else if (room.Name == "library")
            {
                foreach (float z in new[] { -18f, -15f, -13f })
                    Box(m.WoodDark, new Vector3(room.CenterX, room.Height - 0.13f, z), new Vector3(w, 0.26f, 0.22f), 1.2f);
                CeilingRose(-11.5f, room.Height - 0.2f, -16.4f, 0.62f);
            }
            else if (room.Name == "dining")
            {
                foreach (float x in new[] { 10.2f, 12.8f })
                    Box(m.WoodDark, new Vector3(x, room.Height - 0.14f, room.CenterZ), new Vector3(0.2f, 0.28f, d), 1.2f);
                foreach (float z in new[] { -11.8f, -9.5f, -7.2f })
                    Box(m.WoodDark, new Vector3(room.CenterX, room.Height - 0.14f, z), new Vector3(w, 0.28f, 0.2f), 1.2f);
                CeilingRose(11.5f, room.Height - 0.2f, -9.5f, 0.58f);
            }
            else if (room.Name == "parlor")
            {
                MeshBuilder cream = Builder.Batch(m.PlasterWarm);
                cream.Push(new Vector3(11.7f, room.Height - 0.06f, -0.8f), Quaternion.identity, new Vector3(1.5f, 1f, 1.1f));
                cream.Cylinder(Vector3.zero, 1f, 1f, 0.06f, 28, 0.8f, m.BaseColor(m.PlasterWarm));
                cream.Pop();
                MeshBuilder gold = Builder.Batch(m.Gold);
                gold.Push(new Vector3(11.7f, room.Height - 0.1f, -0.8f), Quaternion.identity, new Vector3(1.5f, 1f, 1.1f));
                gold.Torus(Vector3.zero, 0.78f, 0.022f, 32, 6, m.BaseColor(m.Gold));
                gold.Pop();
                CeilingRose(11.7f, room.Height - 0.14f, -0.8f, 0.4f);
            }
            else if (room.Name == "foyer")
            {
                foreach (float x in new[] { -3.4f, 0f, 3.4f })
                    Box(m.WoodDark, new Vector3(x, room.Height - 0.14f, room.CenterZ), new Vector3(0.2f, 0.28f, d), 1.2f);
                foreach (float z in new[] { 3.6f, 5.6f, 7.6f })
                    Box(m.WoodDark, new Vector3(room.CenterX, room.Height - 0.14f, z), new Vector3(w, 0.28f, 0.2f), 1.2f);
                CeilingRose(0f, room.Height - 0.2f, 5.6f, 0.66f);
            }
            else if (room.Name == "hallway")
            {
                foreach (float z in new[] { -9f, -4.5f, 0f, 4.5f })
                    CeilingRose(-11.5f, room.Height - 0.12f, z, 0.34f);
            }
        }

        private void CeilingRose(float x, float y, float z, float radius)
        {
            MeshBuilder gold = Builder.Batch(m.Gold);
            gold.Torus(new Vector3(x, y, z), radius * 0.72f, 0.018f, 24, 6, m.BaseColor(m.Gold));
            MeshBuilder cream = Builder.Batch(m.CeilingCream);
            cream.Cylinder(new Vector3(x, y - 0.03f, z), radius * 0.62f, radius * 0.66f, 0.05f, 20, 0.8f, m.BaseColor(m.CeilingCream));
            MeshBuilder gold2 = Builder.Batch(m.Gold);
            gold2.Cylinder(new Vector3(x, y - 0.07f, z), radius * 0.26f, radius * 0.3f, 0.05f, 16, 0.8f, m.BaseColor(m.Gold));
        }

        private void WallMaterials(RoomDef room, out Material wall, out Material wainscot, out Material trim, out float uv)
        {
            if (room.Name == "ballroom" || room.Name == "library")
            {
                wall = m.WoodDark;
                wainscot = m.WoodWalnut;
                trim = m.WoodDark;
                uv = room.Name == "ballroom" ? 2.6f : 2.2f;
                return;
            }
            if (room.Wall == "plaster")
            {
                wall = m.PlasterWarm;
                wainscot = m.WoodWalnut;
                trim = m.WoodDark;
                uv = 3f;
                return;
            }
            if (room.Wall == "wood")
            {
                wall = m.WoodDark;
                wainscot = m.WoodWalnut;
                trim = m.WoodDark;
                uv = 2.2f;
                return;
            }
            wall = room.Name == "parlor" ? m.WallpaperBlue : room.Name == "dining" ? m.WallpaperRed : m.WallpaperGreen;
            wainscot = m.WoodWalnut;
            trim = m.WoodDark;
            uv = 1.35f;
        }

        private void BuildWalls(RoomDef room)
        {
            WallMaterials(room, out Material wall, out Material wainscot, out Material trim, out float wallUv);
            Dictionary<string, List<Opening>> roomOpenings = openings[room.Name];
            foreach (string side in new[] { "n", "s", "e", "w" })
            {
                roomOpenings.TryGetValue(side, out List<Opening> list);
                BuildWall(room, side, list ?? new List<Opening>(), wall, wainscot, trim, wallUv);
            }
        }

        private void BuildWall(RoomDef room, string side, List<Opening> openingList, Material wall, Material wainscot, Material trim, float wallUv)
        {
            float inset = 0.08f;
            float thickness = 0.12f;
            bool horizontal = side == "n" || side == "s";
            float start = horizontal ? room.X1 : room.Z1;
            float end = horizontal ? room.X2 : room.Z2;
            float fixedPos = side == "w" ? room.X1 + inset : side == "e" ? room.X2 - inset : side == "n" ? room.Z1 + inset : room.Z2 - inset;
            float dir = side == "w" ? 1f : side == "e" ? -1f : side == "n" ? 1f : -1f;
            float h = room.Height;

            List<Opening> sorted = new List<Opening>(openingList);
            sorted.Sort((a, b) => a.Start.CompareTo(b.Start));
            List<Vector2> segments = new List<Vector2>();
            float cursor = start;
            foreach (Opening o in sorted)
            {
                if (o.Start > cursor) segments.Add(new Vector2(cursor, o.Start));
                cursor = Mathf.Max(cursor, o.End);
            }
            if (cursor < end) segments.Add(new Vector2(cursor, end));

            void AddBox(float len, float height, float thick, float along, float y, float offset, Material mat, float uv, bool cast = true)
            {
                Vector3 size = horizontal ? new Vector3(len, height, thick) : new Vector3(thick, height, len);
                Vector3 pos = horizontal
                    ? new Vector3(along, y, fixedPos + dir * offset)
                    : new Vector3(fixedPos + dir * offset, y, along);
                Builder.Box(mat, pos, size, uv);
            }

            void Panel(float alongCenter, float width, float y0, float y1, Material frame, Material inner)
            {
                float yc = (y0 + y1) * 0.5f;
                float ph = y1 - y0;
                if (width < 0.3f || ph < 0.25f) return;
                float proud = thickness * 0.5f + 0.045f;
                AddBox(width, 0.05f, 0.05f, alongCenter, y0 + 0.025f, proud, frame, 0.8f);
                AddBox(width, 0.05f, 0.05f, alongCenter, y1 - 0.025f, proud, frame, 0.8f);
                AddBox(0.05f, ph, 0.05f, alongCenter - width * 0.5f + 0.025f, yc, proud, frame, 0.8f);
                AddBox(0.05f, ph, 0.05f, alongCenter + width * 0.5f - 0.025f, yc, proud, frame, 0.8f);
                if (inner != null)
                    AddBox(width - 0.14f, ph - 0.14f, 0.025f, alongCenter, yc, thickness * 0.5f + 0.03f, inner,
                        inner == m.WoodPanel ? 2.4f : 1.2f);
            }

            foreach (Vector2 seg in segments)
            {
                float len = seg.y - seg.x;
                float center = (seg.x + seg.y) * 0.5f;
                AddBox(len, h, thickness, center, h * 0.5f, 0f, wall, wallUv);
                if (horizontal) Builder.AddCollider(seg.x, seg.y, 0f, h, fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, "wall");
                else Builder.AddCollider(fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, 0f, h, seg.x, seg.y, "wall");

                // baseboard, wainscot board, chair rail, crown
                AddBox(len, 0.14f, 0.06f, center, 0.07f, thickness * 0.5f + 0.03f, trim, 0.8f);
                AddBox(len, 0.8f, 0.035f, center, 0.51f, thickness * 0.5f + 0.02f, wainscot, 1.2f);
                AddBox(len, 0.06f, 0.07f, center, 0.95f, thickness * 0.5f + 0.035f, trim, 0.8f);
                AddBox(len, 0.16f, 0.12f, center, h - 0.1f, thickness * 0.5f + 0.05f, trim, 0.8f);
                AddBox(len, 0.055f, 0.09f, center, h - 0.2f, thickness * 0.5f + 0.045f, trim, 0.8f);
                if (h > 3.4f) AddBox(len, 0.035f, 0.05f, center, 2.65f, thickness * 0.5f + 0.04f, trim, 0.8f);

                // wainscot bays: stiles and slim frames so the lower wall is not one flat board
                int bays = Mathf.Clamp(Mathf.RoundToInt(len / 0.95f), 1, 12);
                for (int i = 0; i < bays; i++)
                {
                    float bw = len / bays;
                    float cx = seg.x + (i + 0.5f) * bw;
                    if (bw > 0.55f) Panel(cx, bw - 0.12f, 0.2f, 0.9f, trim, null);
                    if (i > 0) AddBox(0.05f, 0.78f, 0.045f, seg.x + i * bw, 0.51f, thickness * 0.5f + 0.04f, trim, 0.8f);
                }

                // upper wall: framed panels in tiers, wallpaper or panelled wood inside
                Material panelFrame = room.Wall == "wood" ? m.WoodWalnut : trim;
                Material panelInner = room.Wall == "wood" ? m.WoodPanel : room.Wall == "plaster" ? m.PlasterCream : null;
                List<Vector2> tiers = new List<Vector2>();
                if (h > 6f)
                {
                    tiers.Add(new Vector2(1.12f, 2.55f));
                    tiers.Add(new Vector2(2.75f, 4.55f));
                    tiers.Add(new Vector2(4.75f, h - 0.55f));
                }
                else
                {
                    tiers.Add(new Vector2(1.12f, Mathf.Min(h - 0.55f, 3.32f)));
                    if (h > 4.55f) tiers.Add(new Vector2(Mathf.Min(h - 0.55f, 3.5f), h - 0.55f));
                }
                int cols = room.Name == "ballroom"
                    ? Mathf.Clamp(Mathf.RoundToInt(len / 2.7f), 1, 5)
                    : Mathf.Clamp(Mathf.RoundToInt(len / 1.32f), 1, 9);
                for (int c = 0; c < cols; c++)
                {
                    float pw = len / cols;
                    float cx = seg.x + (c + 0.5f) * pw;
                    if (pw <= 0.7f) continue;
                    foreach (Vector2 tier in tiers) Panel(cx, pw - 0.2f, tier.x, tier.y, panelFrame, panelInner);
                }

                // frieze band under the crown in tall rooms
                if (h > 4.0f)
                {
                    AddBox(len, 0.24f, 0.04f, center, h - 0.46f, thickness * 0.5f + 0.03f, wainscot, 1.1f);
                    AddBox(len, 0.022f, 0.065f, center, h - 0.6f, thickness * 0.5f + 0.05f, m.Gold, 0.8f);
                }

                // dentil cornice in the three formal rooms
                if (room.Name == "ballroom" || room.Name == "foyer" || room.Name == "dining")
                {
                    int dentils = Mathf.Clamp(Mathf.RoundToInt(len / 0.36f), 2, 56);
                    for (int i = 0; i < dentils; i++)
                        AddBox(0.085f, 0.075f, 0.085f, seg.x + (i + 0.5f) * len / dentils, h - 0.285f,
                            thickness * 0.5f + 0.07f, trim, 0.8f);
                }

                // pilasters give each room a different rhythm
                if (room.Name == "ballroom")
                {
                    int count = Mathf.Max(1, Mathf.RoundToInt(len / 3.2f));
                    for (int i = 0; i <= count; i++)
                    {
                        float p = seg.x + len * i / count;
                        AddBox(0.12f, h - 0.2f, 0.1f, p, h * 0.5f, thickness * 0.5f + 0.04f, trim, 0.8f);
                    }
                }
                else if (len > 2.2f)
                {
                    int count = Mathf.Clamp(Mathf.RoundToInt(len / 3.1f), 1, 4);
                    for (int i = 1; i <= count; i++)
                    {
                        float p = seg.x + len * i / (count + 1f);
                        AddBox(0.17f, h - 0.28f, 0.1f, p, h * 0.5f, thickness * 0.5f + 0.045f, trim, 0.8f);
                        AddBox(0.24f, 0.1f, 0.13f, p, 1.02f, thickness * 0.5f + 0.06f, trim, 0.8f);
                        AddBox(0.24f, 0.1f, 0.13f, p, h - 0.34f, thickness * 0.5f + 0.06f, trim, 0.8f);
                    }
                }
            }

            foreach (Opening o in sorted)
            {
                float len = o.End - o.Start;
                float center = (o.Start + o.End) * 0.5f;
                if (o.Top < h - 0.001f)
                {
                    AddBox(len, h - o.Top, thickness, center, (o.Top + h) * 0.5f, 0f, wall, wallUv);
                    if (horizontal) Builder.AddCollider(o.Start, o.End, o.Top, h, fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, "wall");
                    else Builder.AddCollider(fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, o.Top, h, o.Start, o.End, "wall");
                }
                if (o.Kind == "window")
                {
                    AddBox(len, o.Bottom, thickness, center, o.Bottom * 0.5f, 0f, wall, wallUv);
                    if (horizontal) Builder.AddCollider(o.Start, o.End, 0f, o.Bottom, fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, "window sill");
                    else Builder.AddCollider(fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, 0f, o.Bottom, o.Start, o.End, "window sill");
                }
                foreach (float s in new[] { o.Start, o.End })
                    AddBox(0.12f, o.Top, thickness + 0.06f, s, o.Top * 0.5f, 0f, trim, 0.8f);
                AddBox(len + 0.24f, 0.13f, thickness + 0.08f, center, o.Top, 0f, trim, 0.8f);
                if (o.Kind == "door" || o.Kind == "arch")
                    AddBox(len, 0.025f, 0.5f, center, 0.0125f, 0f, m.MarbleDark, 0.8f, false);
            }
        }

        private void BuildWindows()
        {
            foreach (RoomDef room in Rooms)
            {
                foreach (KeyValuePair<string, List<Opening>> entry in openings[room.Name])
                {
                    foreach (Opening o in entry.Value)
                    {
                        if (o.Kind != "window") continue;
                        string side = entry.Key;
                        float inset = 0.08f;
                        float thickness = 0.12f;
                        float dir = side == "w" ? 1f : side == "e" ? -1f : side == "n" ? 1f : -1f;
                        float fixedPos = side == "w" ? room.X1 + inset : side == "e" ? room.X2 - inset : side == "n" ? room.Z1 + inset : room.Z2 - inset;
                        float len = o.End - o.Start;
                        float center = (o.Start + o.End) * 0.5f;
                        float height = o.Top - o.Bottom;
                        Material curtain = m.Curtains[Mathf.Abs((int)(center * 7f) + room.Name.Length) % m.Curtains.Length];
                        if (side == "n" || side == "s")
                        {
                            Props.WindowDressing(Builder, m, center, o.Bottom, fixedPos + dir * (thickness * 0.5f + 0.01f),
                                side == "n" ? 0f : Mathf.PI, len, height, curtain);
                        }
                        else
                        {
                            Props.WindowDressing(Builder, m, fixedPos + dir * (thickness * 0.5f + 0.01f), o.Bottom, center,
                                side == "w" ? Mathf.PI * 0.5f : -Mathf.PI * 0.5f, len, height, curtain);
                        }
                    }
                }
            }
        }

        private void BuildBallroomDetails()
        {
            Props.Staircase(Builder, m, 0f, -8.3f, 4.6f);
            Props.Sign(Builder, m, 0f, -7.55f, "PRIVATE");
            Props.Chandelier(Builder, m, 0f, 5.1f, -6.2f, 1.25f, 7.5f);
            Props.Chandelier(Builder, m, -4.6f, 5.7f, -0.5f, 0.95f, 7.5f);
            Props.Chandelier(Builder, m, 4.6f, 5.7f, -0.5f, 0.95f, 7.5f);
            foreach (Vector2 p in new[] { new Vector2(-7.15f, -11.2f), new Vector2(7.15f, -11.2f), new Vector2(-7.15f, 1.15f), new Vector2(7.15f, 1.15f) })
                Props.Column(Builder, m, p.x, p.y, 6.9f, 0.28f);
            Props.GrandPiano(Builder, m, -5.1f, -1.9f, 0.35f);
            Props.Rug(Builder, m.RugRed, -5.1f, -1.9f, 4.4f, 3.6f, 0.35f);
            Props.RoundTable(Builder, m, 4.9f, -5.6f, m.VelvetCream);
            Props.RoundTable(Builder, m, 4.9f, -0.7f, m.VelvetCream);
            Props.RoundTable(Builder, m, -4.9f, 0.7f, m.VelvetCream);
            Props.ConsoleTable(Builder, m, -7.35f, -5.3f, Mathf.PI * 0.5f, 1.4f);
            Props.ConsoleTable(Builder, m, -7.35f, 1.4f, Mathf.PI * 0.5f, 1.4f);
            Props.ConsoleTable(Builder, m, 7.35f, -4.1f, -Mathf.PI * 0.5f, 1.4f);
            Props.ConsoleTable(Builder, m, 7.35f, -6.5f, -Mathf.PI * 0.5f, 1.4f);
            Props.Vase(Builder, m, -7.25f, -6.9f, 1.0f, m.CeramicWhite, true);
            Props.Vase(Builder, m, 7.25f, -2.9f, 1.0f, m.CeramicWhite, true);
            Props.Vase(Builder, m, -7.25f, -2.9f, 1.0f, m.CeramicBlue, true);
            Props.Vase(Builder, m, 7.25f, -6.9f, 1.0f, m.CeramicWhite, true);
            Props.Painting(Builder, m, -7.8f, 2.2f, -6.9f, Mathf.PI * 0.5f, 1.1f, 1.5f, 0);
            Props.Painting(Builder, m, -7.8f, 2.2f, -3f, Mathf.PI * 0.5f, 1f, 1.3f, 1);
            Props.Painting(Builder, m, 7.8f, 2.2f, -6.9f, -Mathf.PI * 0.5f, 1.1f, 1.5f, 2);
            Props.Painting(Builder, m, 7.8f, 2.2f, -3f, -Mathf.PI * 0.5f, 1f, 1.3f, 3);
            Props.Mirror(Builder, m, 5.5f, 2f, 1.78f, Mathf.PI, 1.6f, 2.2f);
            foreach (Vector2 p in new[] { new Vector2(-7.6f, -5.8f), new Vector2(7.6f, -5.8f), new Vector2(-7.6f, 1.2f), new Vector2(7.6f, 1.2f) })
                Props.WallSconce(Builder, m, p.x, 3f, p.y, p.x < 0f ? Mathf.PI * 0.5f : -Mathf.PI * 0.5f);
            Props.Statue(Builder, m, -6.8f, -10.7f, 0.2f);
            Props.GrandfatherClock(Builder, m, 7.15f, -10.9f, -0.1f);
            Props.CoatRack(Builder, m, -7.35f, -10.9f);
            Props.FoldingScreen(Builder, m, 6.35f, 1.15f, -0.4f);
            Props.Plant(Builder, m, -7.25f, 1.35f, 1f);
            Props.Plant(Builder, m, 7.25f, 1.35f, 1f);
            Props.BalloonCluster(Builder, m, -3.2f, 3.1f, -8f, 8, 0.45f, Builder.Dynamic);
            Props.BalloonCluster(Builder, m, 3.2f, 3.1f, -8f, 8, 0.45f, Builder.Dynamic);
            Props.BalloonCluster(Builder, m, 0f, 3.6f, -9.6f, 6, 0.55f, Builder.Dynamic);
            Props.BalloonCluster(Builder, m, -6.55f, 1.35f, -8.15f, 6, 0.38f, Builder.Dynamic);
            Props.BalloonCluster(Builder, m, 6.55f, 1.35f, -8.15f, 6, 0.38f, Builder.Dynamic);
            Props.Bunting(Builder, m, new Vector3(-7.6f, 5.4f, -9.2f), new Vector3(7.6f, 5.4f, -9.2f), 1.1f, 22);
            Props.Bunting(Builder, m, new Vector3(-7.6f, 5f, 1.4f), new Vector3(7.6f, 5f, 1.4f), 1f, 22);
            Props.Bunting(Builder, m, new Vector3(-7.6f, 4.6f, -3.8f), new Vector3(7.6f, 4.6f, -3.8f), 0.9f, 22);
            Props.PedestalFan(Builder, m, -5.55f, -8.65f, 0.95f);
            Props.GiftCluster(Builder, m, 5.55f, -8.75f, -0.3f, 5);
            Props.GiftCluster(Builder, m, -6.35f, 0.45f, 0.25f, 4);
            Props.Confetti(Builder, m, 0f, -5.9f, 4.7f, 100, 9182u);
            Props.Confetti(Builder, m, 0f, -9.3f, 3.4f, 56, 1829u);
        }

        private void BuildHallwayDetails()
        {
            Props.Rug(Builder, m.RugRed, -11.5f, -1.5f, 2.2f, 15.5f);
            Props.ConsoleTable(Builder, m, -14.25f, -4.5f, Mathf.PI * 0.5f, 1.4f);
            Props.ConsoleTable(Builder, m, -14.25f, 1.5f, Mathf.PI * 0.5f, 1.4f);
            Props.ConsoleTable(Builder, m, -14.25f, 6.5f, Mathf.PI * 0.5f, 1.4f);
            Props.Vase(Builder, m, -14.15f, -4.5f, 1f, m.CeramicBlue, true);
            Props.Vase(Builder, m, -14.15f, 1.5f, 1f, m.CeramicWhite, false);
            Props.Vase(Builder, m, -14.15f, 6.5f, 1f, m.CeramicWhite, true);
            Props.Painting(Builder, m, -14.82f, 2.1f, -4.5f, Mathf.PI * 0.5f, 0.9f, 1.2f, 1);
            Props.Painting(Builder, m, -14.82f, 2.1f, 1.5f, Mathf.PI * 0.5f, 0.9f, 1.2f, 2);
            Props.Painting(Builder, m, -14.82f, 2.1f, 6.5f, Mathf.PI * 0.5f, 0.9f, 1.2f, 3);
            Props.Painting(Builder, m, -8.18f, 2.1f, -5f, -Mathf.PI * 0.5f, 0.9f, 1.2f, 4);
            Props.Painting(Builder, m, -8.18f, 2.1f, 2f, -Mathf.PI * 0.5f, 0.9f, 1.2f, 5);
            Props.GrandfatherClock(Builder, m, -14.3f, 7.6f, Mathf.PI * 0.5f);
            Props.CoatRack(Builder, m, -14.2f, 3.4f);
            Props.UmbrellaStand(Builder, m, -14.2f, 2.4f);
            Props.Sideboard(Builder, m, -14.2f, -10.6f, Mathf.PI * 0.5f, 1.6f);
            Props.Statue(Builder, m, -9.2f, -6f, -0.3f);
            Props.Plant(Builder, m, -9.1f, 7f, 0.9f);
            Props.WallNiche(Builder, m, -14.9f, 0.7f, -6.5f, Mathf.PI * 0.5f, 1.05f, 1.8f);
            Props.WallNiche(Builder, m, -14.9f, 0.7f, 4.5f, Mathf.PI * 0.5f, 1.05f, 1.8f);
            Props.Bust(Builder, m, -14.2f, -6.5f, Mathf.PI * 0.5f, 0.9f);
            Props.Bust(Builder, m, -14.2f, 4.5f, Mathf.PI * 0.5f, 0.9f);
            Props.Bench(Builder, m, -14.25f, -1.2f, Mathf.PI * 0.5f, m.VelvetGreen);
            foreach (float z in new[] { -9f, -5f, 1f, 6f })
                Props.WallSconce(Builder, m, -14.9f, 2.55f, z, Mathf.PI * 0.5f);
            Props.BalloonCluster(Builder, m, -9.2f, 2.5f, -8.3f, 7, 0.4f, Builder.Dynamic);
            Props.BalloonCluster(Builder, m, -9.2f, 2.5f, 0.6f, 7, 0.4f, Builder.Dynamic);
            Props.Bunting(Builder, m, new Vector3(-14.4f, 3.35f, -11f), new Vector3(-14.4f, 3.35f, 7f), 0.35f, 20);
            Props.Bunting(Builder, m, new Vector3(-9f, 3.35f, -11f), new Vector3(-9f, 3.35f, 7f), 0.35f, 20);
            Props.GiftCluster(Builder, m, -13.65f, -1.35f, Mathf.PI * 0.5f, 4);
            Props.Confetti(Builder, m, -11.4f, -1.5f, 5.2f, 72, 7123u);
            Props.BooksStack(Builder, m, -14f, -12.5f);
        }

        private void BuildLibraryDetails()
        {
            Props.Rug(Builder, m.RugGreen, -11.5f, -16.4f, 6f, 7.4f);
            Props.Bookshelf(Builder, m, -14.55f, -19.4f, Mathf.PI * 0.5f, 2.4f, 2.7f);
            Props.Bookshelf(Builder, m, -14.55f, -16.7f, Mathf.PI * 0.5f, 2.4f, 2.7f);
            Props.Bookshelf(Builder, m, -14.55f, -14f, Mathf.PI * 0.5f, 2.4f, 2.7f);
            Props.Bookshelf(Builder, m, -13.2f, -20.55f, 0f, 2.6f, 2.7f);
            Props.Bookshelf(Builder, m, -10.3f, -20.55f, 0f, 2.6f, 2.7f);
            Props.Bookshelf(Builder, m, -8.55f, -19.2f, -Mathf.PI * 0.5f, 2.2f, 2.7f);
            Props.Bookshelf(Builder, m, -8.55f, -14.2f, -Mathf.PI * 0.5f, 2.2f, 2.7f);
            Props.Ladder(Builder, m, -14.1f, -17.8f, Mathf.PI * 0.5f, 2.6f);
            Props.Fireplace(Builder, m, -8.45f, -16.5f, -Mathf.PI * 0.5f);
            Props.RoundTable(Builder, m, -11.4f, -16.2f, m.VelvetGreen);
            Props.Armchair(Builder, m, -9.7f, -18.6f, -0.7f, m.LeatherGreen);
            Props.Armchair(Builder, m, -9.7f, -14.2f, 2.4f, m.LeatherBrown);
            Props.Globe(Builder, m, -13.7f, -13f, 0.3f);
            Props.BooksStack(Builder, m, -13.6f, -12.9f);
            Props.BooksStack(Builder, m, -9.3f, -20f);
            Props.Vase(Builder, m, -8.6f, -12.6f, 0.9f, m.CeramicBlue, false);
            Props.Painting(Builder, m, -8.2f, 2.4f, -16.5f, -Mathf.PI * 0.5f, 1.2f, 1.4f, 0);
            Props.Candelabra(Builder, m, -11.4f, 0.84f, -16.2f, 0.8f);
        }

        private void BuildDiningDetails()
        {
            Props.Rug(Builder, m.RugRed, 11.5f, -9.5f, 5.6f, 6.4f);
            Props.LongTable(Builder, m, 11.5f, -9.5f, Mathf.PI * 0.5f, 4.2f);
            Props.ChinaCabinet(Builder, m, 14.35f, -12f, -Mathf.PI * 0.5f);
            Props.Sideboard(Builder, m, 10.6f, -13.5f, 0f, 1.8f);
            Props.Chandelier(Builder, m, 11.5f, 3.22f, -9.5f, 0.72f, 4.6f);
            Props.Painting(Builder, m, 8.2f, 2.3f, -12f, Mathf.PI * 0.5f, 1f, 1.3f, 2);
            Props.Painting(Builder, m, 8.2f, 2.3f, -6.4f, Mathf.PI * 0.5f, 1f, 1.3f, 4);
            Props.WallNiche(Builder, m, 14.9f, 0.7f, -7.6f, -Mathf.PI * 0.5f, 1.05f, 1.8f);
            Props.Bust(Builder, m, 14.2f, -7.6f, -Mathf.PI * 0.5f, 0.9f);
            Props.Candelabra(Builder, m, 10.6f, 1.02f, -13.5f, 0.5f);
            Props.Plant(Builder, m, 14.2f, -6f, 0.9f);
            Props.WallSconce(Builder, m, 14.85f, 2.6f, -6.2f, -Mathf.PI * 0.5f);
            Props.WallSconce(Builder, m, 14.85f, 2.6f, -13f, -Mathf.PI * 0.5f);
        }

        private void BuildParlorDetails()
        {
            Props.Rug(Builder, m.RugBlue, 11.7f, -0.8f, 5.2f, 5.6f);
            Props.Fireplace(Builder, m, 14.4f, -0.5f, -Mathf.PI * 0.5f);
            Props.Sofa(Builder, m, 11.6f, -3.3f, 0f, m.VelvetBlue, 2.1f);
            Props.Armchair(Builder, m, 9.8f, -2f, Mathf.PI * 0.5f, m.VelvetBlue);
            Props.Armchair(Builder, m, 9.8f, 1f, Mathf.PI * 0.5f, m.VelvetBlue);
            Props.CoffeeTable(Builder, m, 11.9f, -0.4f);
            Props.Bookshelf(Builder, m, 8.55f, 1f, Mathf.PI * 0.5f, 2f, 2.2f);
            Props.Mirror(Builder, m, 12.5f, 1.9f, -4.88f, 0f, 1.2f, 1.7f);
            Props.Gramophone(Builder, m, 13.8f, 3.1f, -0.4f);
            Props.Plant(Builder, m, 9.1f, 3.3f, 1f);
            Props.Vase(Builder, m, 14f, 2.8f, 0.9f, m.CeramicBlue, true);
            Props.Painting(Builder, m, 11.5f, 2.2f, 3.8f, Mathf.PI, 1f, 1.3f, 1);
            Props.Painting(Builder, m, 14.82f, 2.2f, -3.3f, -Mathf.PI * 0.5f, 0.9f, 1.2f, 3);
            Props.WallNiche(Builder, m, 14.9f, 0.7f, 3.2f, -Mathf.PI * 0.5f, 1.05f, 1.8f);
            Props.Bust(Builder, m, 14.2f, 3.2f, -Mathf.PI * 0.5f, 0.9f);
            Props.WallSconce(Builder, m, 8.2f, 2.5f, -3f, Mathf.PI * 0.5f);
            Props.WallSconce(Builder, m, 8.2f, 2.5f, 2f, Mathf.PI * 0.5f);
        }

        private void BuildFoyerDetails()
        {
            Props.Rug(Builder, m.RugRed, 0f, 5.6f, 6.2f, 4.2f);
            Props.Chandelier(Builder, m, 0f, 3.55f, 5.6f, 0.76f, 5.0f);
            Props.DoorPanel(Builder, m, -0.9f, 8.86f, 1.8f, 3.2f, 0);
            Props.DoorPanel(Builder, m, 0.9f, 8.86f, 1.8f, 3.2f, 1);
            Builder.AddCollider(-1.8f, 1.8f, 0f, 3.2f, 8.8f, 8.95f, "door");
            Box(m.Gold, new Vector3(0f, 3.3f, 8.82f), new Vector3(3.8f, 0.12f, 0.16f), 0.8f);
            Box(m.Gold, new Vector3(0f, 4.05f, 8.82f), new Vector3(3.8f, 0.12f, 0.16f), 0.8f);
            foreach (float x in new[] { -1.85f, 1.85f }) Box(m.Gold, new Vector3(x, 3.67f, 8.82f), new Vector3(0.12f, 0.9f, 0.16f), 0.8f);
            foreach (float x in new[] { -0.9f, 0f, 0.9f }) Box(m.Gold, new Vector3(x, 3.67f, 8.82f), new Vector3(0.05f, 0.75f, 0.1f), 0.8f);
            Box(m.Glass, new Vector3(0f, 3.67f, 8.84f), new Vector3(3.5f, 0.75f, 0.02f), 1f);
            Box(m.Gold, new Vector3(0f, 4.16f, 8.82f), new Vector3(4f, 0.14f, 0.2f), 0.8f);
            Box(m.Gold, new Vector3(0f, 4.26f, 8.82f), new Vector3(0.5f, 0.1f, 0.18f), 0.8f);
            Props.ConsoleTable(Builder, m, 7.62f, 5f, -Mathf.PI * 0.5f, 1.4f);
            Props.Mirror(Builder, m, 7.88f, 2f, 5f, -Mathf.PI * 0.5f, 1.2f, 1.8f);
            Props.CoatRack(Builder, m, -7.4f, 7.3f, Mathf.PI * 0.5f);
            Props.Bench(Builder, m, -3.2f, 8.4f, 0f, m.VelvetRed);
            Props.Plant(Builder, m, -7.2f, 3f, 1.15f);
            Props.Plant(Builder, m, 7.2f, 7.8f, 1.15f);
            Props.UmbrellaStand(Builder, m, -7.4f, 8.25f);
            Props.Painting(Builder, m, -7.8f, 2.3f, 2.8f, Mathf.PI * 0.5f, 1f, 1.3f, 5);
            Props.Painting(Builder, m, 7.8f, 2.3f, 7.4f, -Mathf.PI * 0.5f, 1f, 1.3f, 0);
            Props.WallNiche(Builder, m, -5.5f, 0.7f, 2.1f, 0f, 1.05f, 1.8f);
            Props.WallNiche(Builder, m, 5.5f, 0.7f, 2.1f, 0f, 1.05f, 1.8f);
            Props.Bust(Builder, m, -5.5f, 2.75f, 0f, 0.9f);
            Props.Bust(Builder, m, 5.5f, 2.75f, 0f, 0.9f);
            Props.WallSconce(Builder, m, -7.9f, 2.8f, 3.8f, Mathf.PI * 0.5f);
            Props.WallSconce(Builder, m, 7.9f, 2.8f, 6.4f, -Mathf.PI * 0.5f);
            Props.WallSconce(Builder, m, -2.6f, 2.7f, 8.82f, Mathf.PI);
            Props.WallSconce(Builder, m, 2.6f, 2.7f, 8.82f, Mathf.PI);
            Props.BalloonCluster(Builder, m, -2.5f, 3.2f, 7.8f, 6, 0.4f, Builder.Dynamic);
            Props.BalloonCluster(Builder, m, 2.5f, 3.2f, 7.8f, 6, 0.4f, Builder.Dynamic);
            Props.Bunting(Builder, m, new Vector3(-7.6f, 4.4f, 3.2f), new Vector3(7.6f, 4.4f, 3.2f), 0.8f, 20);
        }

        private void BuildBarrier()
        {
            barrier = new GameObject("Velvet Rope Barrier");
            barrier.transform.SetParent(Root, false);
            barrier.layer = GameConfig.WorldLayer;
            MeshBuilder mb = new MeshBuilder();
            for (int s = -1; s <= 1; s += 2)
            {
                mb.Cylinder(new Vector3(s * 3f, 0.525f, 0f), 0.04f, 0.05f, 1.05f, 10, 1f, m.BaseColor(m.Brass));
                mb.Sphere(new Vector3(s * 3f, 1.07f, 0f), 0.07f, 10, 7, 1f, m.BaseColor(m.Brass));
            }
            Vector3 prev = new Vector3(-3f, 1.02f, 0f);
            for (int i = 1; i <= 20; i++)
            {
                float t = i / 20f;
                Vector3 p = MathX.Bezier(new Vector3(-3f, 1.02f, 0f), new Vector3(0f, 0.72f, 0f), new Vector3(3f, 1.02f, 0f), t);
                mb.CylinderBetween(prev, p, 0.035f, 0.035f, 8, 1f, m.BaseColor(m.VelvetRed), false);
                prev = p;
            }
            Mesh mesh = mb.Build("barrier");
            MeshFilter filter = barrier.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = barrier.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = m.VertexColored;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            barrier.transform.position = new Vector3(0f, 0f, 2.02f);
            barrierCollider = new BoxCollider3D(-3.15f, 3.15f, 0f, 1.2f, 1.9f, 2.14f, "player-barrier");
            Colliders.Add(barrierCollider);
        }

        public void RemoveBarrier()
        {
            if (barrier != null) barrier.SetActive(false);
            if (barrierCollider != null) Colliders.Remove(barrierCollider);
        }

        public void ResetBarrier()
        {
            if (barrier != null) barrier.SetActive(true);
            if (barrierCollider != null && !Colliders.Contains(barrierCollider)) Colliders.Add(barrierCollider);
        }

        private void BuildLights()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0041f;
            RenderSettings.fogColor = new Color(0.052f, 0.055f, 0.082f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.36f, 0.39f, 0.49f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.27f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.12f, 0.09f, 0.08f);
            RenderSettings.ambientIntensity = 0.78f;

            GameObject moonGo = new GameObject("Moonlight");
            moonGo.transform.SetParent(Root, false);
            moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.66f, 0.75f, 1f);
            moon.intensity = 1.28f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.82f;
            moon.shadowBias = 0.02f;
            moon.shadowNormalBias = 0.32f;
            Vector3 moonPos = new Vector3(1.5f, 13f, -26f);
            Vector3 moonTarget = new Vector3(0f, 1.2f, -5f);
            moonGo.transform.rotation = Quaternion.LookRotation((moonTarget - moonPos).normalized);

            GameObject fillGo = new GameObject("Warm Fill");
            fillGo.transform.SetParent(Root, false);
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(1f, 0.84f, 0.66f);
            fill.intensity = 0.3f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 1.2f, -5f) - new Vector3(0f, 6f, 12f)).normalized);

            GameObject spotGo = new GameObject("Chandelier Light");
            spotGo.transform.SetParent(Root, false);
            spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.84f, 0.66f);
            spot.intensity = 20.5f;
            spot.range = 29f;
            spot.spotAngle = 112f;
            spot.innerSpotAngle = 58f;
            spot.shadows = LightShadows.Soft;
            spot.shadowStrength = 0.9f;
            spot.transform.position = new Vector3(0f, 7.1f, -6.2f);
            spot.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            AddShadowSpot(new Vector3(-13.1f, 4.15f, -18f), new Vector3(-10.5f, 0f, -15.2f), 7f, 9f, 76f, new Color(1f, 0.82f, 0.58f));
            AddShadowSpot(new Vector3(13.2f, 4.25f, -11.2f), new Vector3(10.3f, 0f, -8.2f), 6.5f, 9f, 78f, new Color(1f, 0.68f, 0.56f));
            AddShadowSpot(new Vector3(-11.5f, 3.55f, -4.1f), new Vector3(-11.4f, 0f, -1.1f), 5f, 8.5f, 80f, new Color(0.7f, 1f, 0.86f));
            AddShadowSpot(new Vector3(13.1f, 3.95f, -2.1f), new Vector3(10.9f, 0f, 0.1f), 5f, 8.5f, 78f, new Color(0.64f, 0.8f, 1f));

            AddPoint(new Vector3(-4.6f, 5f, -0.5f), 6.5f, 15f, new Color(1f, 0.88f, 0.7f));
            AddPoint(new Vector3(4.6f, 5f, -0.5f), 6.5f, 15f, new Color(1f, 0.88f, 0.7f));
            AddPoint(new Vector3(0f, 4.2f, 5.6f), 6.5f, 17f, new Color(0.9f, 0.8f, 1f));
            AddPoint(new Vector3(-11.5f, 2.9f, -3f), 2.8f, 12f, new Color(0.72f, 1f, 0.86f));
            AddPoint(new Vector3(-11.5f, 3.1f, -16.5f), 3.2f, 13f, new Color(1f, 0.84f, 0.62f));
            AddPoint(new Vector3(11.5f, 3.4f, -9.5f), 2.8f, 13f, new Color(1f, 0.62f, 0.58f));
            AddPoint(new Vector3(11.7f, 2.9f, -0.6f), 2.4f, 11f, new Color(0.62f, 0.8f, 1f));
            AddPoint(new Vector3(0f, 3.0f, 1.0f), 3.8f, 13f, new Color(0.86f, 0.8f, 1f));
            AddPoint(new Vector3(-5.1f, 3.4f, -2.2f), 2.7f, 9f, new Color(1f, 0.78f, 0.6f));
            AddPoint(new Vector3(0f, 2.6f, -9.6f), 3.4f, 12f, new Color(1f, 0.82f, 0.66f));
            Light fire = AddPoint(new Vector3(14f, 1f, -0.5f), 4f, 8f, new Color(1f, 0.45f, 0.16f));
            fireLights.Add(fire);
            fireBase.Add(4f);
            Light fire2 = AddPoint(new Vector3(-8.8f, 1f, -16.5f), 3.5f, 7f, new Color(1f, 0.45f, 0.16f));
            fireLights.Add(fire2);
            fireBase.Add(3.5f);
        }

        private Light AddShadowSpot(Vector3 position, Vector3 target, float intensity, float range, float angle, Color color)
        {
            GameObject go = new GameObject("Room Shadow Spot");
            go.transform.SetParent(Root, false);
            go.transform.position = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = angle * 0.58f;
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.92f;
            light.shadowBias = 0.025f;
            light.shadowNormalBias = 0.35f;
            light.shadowCustomResolution = 512;
            go.transform.rotation = Quaternion.LookRotation((target - position).normalized);
            shadowSpots.Add(light);
            return light;
        }

        private Light AddPoint(Vector3 position, float intensity, float range, Color color)
        {
            GameObject go = new GameObject("Point Light");
            go.transform.SetParent(Root, false);
            go.transform.position = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            pointLights.Add(light);
            return light;
        }

        private void BuildDust()
        {
            CreateDust(new Vector3(0f, 3.6f, -5f), new Vector3(15f, 6.6f, 13f), 520);
            CreateDust(new Vector3(-11.5f, 1.9f, -2f), new Vector3(6f, 3.4f, 18.5f), 240);
            CreateDust(new Vector3(11.5f, 2.1f, -5f), new Vector3(6f, 3.8f, 16.5f), 180);
        }

        private void CreateDust(Vector3 center, Vector3 size, int maxParticles)
        {
            GameObject go = new GameObject("Dust");
            go.transform.SetParent(Root, false);
            go.transform.position = center;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.startLifetime = 14f;
            main.startSpeed = 0.02f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f, 0.018f);
            main.startColor = new Color(1f, 0.92f, 0.78f, 0.16f);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.001f;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = maxParticles / 14f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.01f, 0.01f);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = m.Dust;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 0.035f;
            ps.Play();
            dust.Add(ps);
        }

        private void BuildShafts()
        {
            foreach (float x in new[] { -4.5f, 0f, 4.5f })
            {
                foreach (float ry in new[] { 0f, 90f })
                {
                    GameObject go = new GameObject("Light Shaft");
                    go.transform.SetParent(Root, false);
                    go.transform.position = new Vector3(x, 3.2f, -9.2f);
                    go.transform.rotation = Quaternion.Euler(52f, ry, 0f);
                    Mesh mesh = new Mesh();
                    mesh.name = "shaft";
                    mesh.vertices = new[]
                    {
                        new Vector3(-1f, -3.8f, 0f), new Vector3(1f, -3.8f, 0f),
                        new Vector3(1f, 3.8f, 0f), new Vector3(-1f, 3.8f, 0f)
                    };
                    mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
                    mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                    mesh.RecalculateNormals();
                    mesh.RecalculateBounds();
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = m.Shaft;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    shafts.Add(go);
                }
            }
        }

        private void BuildWaypoints()
        {
            Vector2[] pts =
            {
                new Vector2(0f, 7f), new Vector2(0f, 4.2f), new Vector2(0f, 2.6f), new Vector2(0f, -1f),
                new Vector2(0f, -5f), new Vector2(-4.8f, -4.5f), new Vector2(-6.8f, -5.5f), new Vector2(-9.8f, -6f),
                new Vector2(-11.5f, -3f), new Vector2(-11.5f, 2f), new Vector2(-11.5f, 6f), new Vector2(-11.5f, -1f),
                new Vector2(-11.5f, -8.5f), new Vector2(-11.5f, -13.5f), new Vector2(-11.5f, -17f), new Vector2(-10f, -19.5f),
                new Vector2(-13.5f, -14.5f), new Vector2(-11.5f, -10f), new Vector2(-9.8f, -6f), new Vector2(-6.8f, -5.5f),
                new Vector2(0f, -4f), new Vector2(4.8f, -4.5f), new Vector2(6.8f, -8.5f), new Vector2(9.8f, -9f),
                new Vector2(11.5f, -9.5f), new Vector2(11.5f, -12.5f), new Vector2(11.5f, -6.5f), new Vector2(11.5f, -4.2f),
                new Vector2(11.5f, -1f), new Vector2(11.5f, 2.5f), new Vector2(9.8f, 3f), new Vector2(6.8f, 3f),
                new Vector2(3.5f, 4.5f), new Vector2(0f, 6f)
            };
            foreach (Vector2 p in pts) Waypoints.Add(new Vector3(p.x, 0f, p.y));
        }

        public void Update(float dt)
        {
            time += dt;
            float flicker = 0.85f + Mathf.Sin(time * 13.1f) * 0.08f + Mathf.Sin(time * 7.3f + 1.2f) * 0.06f;
            for (int i = 0; i < fireLights.Count; i++)
                fireLights[i].intensity = (i < fireBase.Count ? fireBase[i] : 3f) * flicker;
            if (m.Flame != null) m.Flame.SetColor("_BaseColor", new Color(1f, 0.66f, 0.32f) * (2f + flicker * 0.4f));
            if (m.Ember != null) m.Ember.SetColor("_BaseColor", new Color(1f, 0.32f, 0.08f) * (1.3f + flicker * 0.4f));
        }

        public void SetShadowQuality(string level)
        {
            bool on = level != "off";
            if (moon != null)
            {
                moon.shadows = on ? LightShadows.Soft : LightShadows.None;
                moon.shadowCustomResolution = level == "high" ? 2048 : 1024;
            }
            if (spot != null)
            {
                spot.shadows = on ? LightShadows.Soft : LightShadows.None;
                spot.shadowCustomResolution = level == "high" ? 2048 : 1024;
            }
            foreach (Light roomSpot in shadowSpots)
            {
                if (roomSpot == null) continue;
                roomSpot.shadows = on ? LightShadows.Soft : LightShadows.None;
                roomSpot.shadowCustomResolution = level == "high" ? 1024 : 512;
            }
        }

        public void SetAtmosphere(bool on)
        {
            foreach (ParticleSystem ps in dust) ps.gameObject.SetActive(on);
            foreach (GameObject shaft in shafts) shaft.SetActive(on);
        }

        public RoomDef RoomAt(float x, float z)
        {
            foreach (RoomDef room in Rooms)
            {
                if (x >= room.X1 && x <= room.X2 && z >= room.Z1 && z <= room.Z2) return room;
            }
            return null;
        }

        public LevelDefinition Definition => LevelCatalog.Mansion;
        public string SurfaceAt(float x, float z) { return Surfaces.At(x, z); }
        public string ZoneLabelAt(float x, float z)
        {
            RoomDef room = RoomAt(x, z);
            return room != null ? room.Label : Definition.Name;
        }
        public List<BoxCollider3D> GetColliders() { return Colliders; }
        public NavGrid GetNav() { return Nav; }
        public List<Vector3> GetWaypoints() { return Waypoints; }
        public Vector3 GetPlayerSpawn() { return PlayerSpawn; }
        public Vector3 GetSeekerSpawn() { return SeekerSpawn; }
        public Vector3 GetHunterSpawn() { return HunterSpawn; }
        public HiderPlan[] GetHiderPlans() { return LevelPlans; }
        public HidingSpot[] GetAlternateSpots() { return LevelAltSpots; }
    }
}
