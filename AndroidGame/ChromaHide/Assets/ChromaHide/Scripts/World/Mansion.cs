using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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
            if (x > -13.25f && x < -9.75f && z > -7.5f && z < 4.5f) return "rug";
            if (x > -14.5f && x < -8.5f && z > -20.1f && z < -12.7f) return "rug";
            if (x > 8.7f && x < 14.3f && z > -12.7f && z < -6.3f) return "rug";
            if (x > 9.1f && x < 14.3f && z > -3.6f && z < 2.0f) return "rug";
            if (x > -3.1f && x < 3.1f && z > 3.5f && z < 7.7f) return "rug";

            if (x > 15f || (x > 8f && z < -24f)) return "marble";
            if (x >= -8f && x <= 8f && z < -12f && z > -24f) return "marble";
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
            Rooms.Add(new RoomDef("hallway", "The West Hall", -15f, -8f, -12f, 8f, 3.9f, "wallpaper", "checker"));
            Rooms.Add(new RoomDef("library", "The Library", -15f, -8f, -21f, -12f, 4.5f, "wood", "parquet"));
            Rooms.Add(new RoomDef("dining", "The Dining Room", 8f, 15f, -14f, -5f, 4.6f, "wallpaper", "parquet"));
            Rooms.Add(new RoomDef("parlor", "The Parlor", 8f, 15f, -5f, 4f, 4.3f, "wallpaper", "oak"));
            Rooms.Add(new RoomDef("foyer", "The Entrance Hall", -8f, 8f, 2f, 9f, 5.0f, "plaster", "checker"));
            Rooms.Add(new RoomDef("gallery", "The Long Gallery", -8f, 8f, -24f, -12f, 5.4f, "plaster", "checker"));
            Rooms.Add(new RoomDef("study", "The Study", -15f, -8f, -30f, -21f, 4.2f, "wood", "parquet"));
            Rooms.Add(new RoomDef("billiard", "The Billiard Room", -8f, 8f, -34f, -24f, 4.6f, "wood", "oak"));
            Rooms.Add(new RoomDef("cellar", "The Wine Cellar", 8f, 18f, -34f, -24f, 3.4f, "stone", "tile"));
            Rooms.Add(new RoomDef("pantry", "The Servants' Hall", 8f, 15f, -24f, -14f, 3.8f, "plaster", "oak"));
            Rooms.Add(new RoomDef("kitchen", "The Kitchen", 15f, 27f, -24f, -5f, 4.2f, "plaster", "tile"));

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
                        new Opening(-8f, -6f, 1.05f, 3.2f, "window"), new Opening(-2f, 0f, 1.05f, 3.2f, "window"),
                        new Opening(3f, 5f, 1.05f, 3.2f, "window")
                    },
                    ["s"] = new List<Opening> { new Opening(-13f, -10f, 1.05f, 3.2f, "window") }
                },
                ["library"] = new Dictionary<string, List<Opening>>
                {
                    ["s"] = new List<Opening> { new Opening(-13f, -10f, 0f, 3f, "arch") },
                    ["w"] = new List<Opening> { new Opening(-19f, -17f, 2.95f, 4.15f, "window"), new Opening(-15f, -13.5f, 2.95f, 4.15f, "window") },
                    ["n"] = new List<Opening> { new Opening(-13f, -10f, 0f, 3f, "arch") },
                    ["e"] = new List<Opening> { new Opening(-15.2f, -13.2f, 0f, 3f, "arch") }
                },
                ["dining"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(-10f, -8f, 0f, 2.95f, "arch") },
                    ["s"] = new List<Opening> { new Opening(10.5f, 12.5f, 0f, 2.95f, "arch") },
                    ["n"] = new List<Opening> { new Opening(10.2f, 12.2f, 0f, 2.95f, "arch") },
                    ["e"] = new List<Opening> { new Opening(-10.8f, -9f, 0f, 2.95f, "arch") }
                },
                ["parlor"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(-2f, 0f, 0f, 2.95f, "arch"), new Opening(2.4f, 3.6f, 0f, 2.95f, "arch") },
                    ["n"] = new List<Opening> { new Opening(10.5f, 12.5f, 0f, 2.95f, "arch") },
                    ["s"] = new List<Opening> { new Opening(10f, 13f, 1f, 3.4f, "window") }
                },
                ["gallery"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(-23.5f, -21.5f, 0f, 3f, "arch"), new Opening(-15.2f, -13.2f, 0f, 3f, "arch") },
                    ["e"] = new List<Opening> { new Opening(-20f, -18f, 0f, 3f, "arch") },
                    ["n"] = new List<Opening> { new Opening(-2.5f, 2.5f, 0f, 3.2f, "arch") }
                },
                ["study"] = new Dictionary<string, List<Opening>>
                {
                    ["s"] = new List<Opening> { new Opening(-13f, -10f, 0f, 3f, "arch") },
                    ["e"] = new List<Opening> { new Opening(-29f, -27f, 0f, 3f, "arch"), new Opening(-23.5f, -21.5f, 0f, 3f, "arch") },
                    ["n"] = new List<Opening> { new Opening(-13f, -10f, 1f, 3.4f, "window") }
                },
                ["billiard"] = new Dictionary<string, List<Opening>>
                {
                    ["s"] = new List<Opening> { new Opening(-2.5f, 2.5f, 0f, 3.2f, "arch") },
                    ["w"] = new List<Opening> { new Opening(-29f, -27f, 0f, 3f, "arch") },
                    ["e"] = new List<Opening> { new Opening(-31f, -29f, 0f, 3f, "arch") },
                    ["n"] = new List<Opening> { new Opening(-5.5f, -3.5f, 1f, 3.6f, "window"), new Opening(3.5f, 5.5f, 1f, 3.6f, "window") }
                },
                ["cellar"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(-31f, -29f, 0f, 2.8f, "arch") },
                    ["s"] = new List<Opening> { new Opening(11f, 13f, 0f, 2.8f, "arch") }
                },
                ["pantry"] = new Dictionary<string, List<Opening>>
                {
                    ["s"] = new List<Opening> { new Opening(10.2f, 12.2f, 0f, 2.95f, "arch") },
                    ["w"] = new List<Opening> { new Opening(-20f, -18f, 0f, 3f, "arch") },
                    ["n"] = new List<Opening> { new Opening(11f, 13f, 0f, 2.8f, "arch") },
                    ["e"] = new List<Opening> { new Opening(-20f, -18f, 0f, 3f, "arch") }
                },
                ["kitchen"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(-20f, -18f, 0f, 3f, "arch"), new Opening(-10.8f, -9f, 0f, 2.95f, "arch") },
                    ["e"] = new List<Opening> { new Opening(-20f, -17f, 1.1f, 3.4f, "window"), new Opening(-12f, -9f, 1.1f, 3.4f, "window") },
                    ["n"] = new List<Opening> { new Opening(18f, 21f, 1.1f, 3.4f, "window"), new Opening(23f, 26f, 1.1f, 3.4f, "window") },
                    ["s"] = new List<Opening> { new Opening(18f, 21f, 1.1f, 3.4f, "window"), new Opening(22f, 25f, 1.1f, 3.4f, "window") }
                },
                ["foyer"] = new Dictionary<string, List<Opening>>
                {
                    ["w"] = new List<Opening> { new Opening(4f, 6f, 0f, 2.95f, "arch") },
                    ["e"] = new List<Opening> { new Opening(2.4f, 3.6f, 0f, 2.95f, "arch") },
                    ["n"] = new List<Opening> { new Opening(-3.2f, 3.2f, 0f, 4f, "arch") },
                    ["s"] = new List<Opening>
                    {
                        new Opening(-1.8f, 1.8f, 0f, 3.2f, "door"), new Opening(-6f, -3f, 1.1f, 3.6f, "window"),
                        new Opening(3f, 6f, 1.1f, 3.6f, "window")
                    }
                }
            };
        }

        public void Build()
        {
            Collision.Zones.Clear();
            Collision.Zones.Add(new Rect(-15.6f, -34.6f, 43.2f, 44.2f));

            foreach (RoomDef room in Rooms) { Builder.Chunk = room.Name; BuildFloor(room); }
            foreach (RoomDef room in Rooms) { Builder.Chunk = room.Name; BuildCeiling(room); }

            // Ballroom inlay and border
            Builder.Chunk = "ballroom";
            MeshBuilder inlay = Builder.Batch(m.MarbleInlay);
            inlay.Cylinder(new Vector3(0f, 0.014f, -4.5f), 2.15f, 2.15f, 0.02f, 48, 0.25f, Color.white);
            MeshBuilder dark = Builder.Batch(m.MarbleDark);
            dark.Cylinder(new Vector3(0f, 0.012f, -4.5f), 2.45f, 2.45f, 0.015f, 48, 0.25f, m.BaseColor(m.MarbleDark));
            MeshBuilder goldRing = Builder.Batch(m.Gold);
            goldRing.Torus(new Vector3(0f, 0.026f, -4.5f), 2.31f, 0.016f, 48, 6, m.BaseColor(m.Gold));
            Box(m.MarbleDark, new Vector3(0f, 0.012f, 1.72f), new Vector3(15.4f, 0.02f, 0.36f));
            Box(m.MarbleDark, new Vector3(0f, 0.012f, -11.72f), new Vector3(15.4f, 0.02f, 0.36f));
            Box(m.MarbleDark, new Vector3(-7.72f, 0.012f, -5f), new Vector3(0.36f, 0.02f, 13.8f));
            Box(m.MarbleDark, new Vector3(7.72f, 0.012f, -5f), new Vector3(0.36f, 0.02f, 13.8f));

            Builder.Chunk = "ballroom"; BuildBallroomDetails();
            Builder.Chunk = "hallway"; BuildHallwayDetails();
            Builder.Chunk = "library"; BuildLibraryDetails();
            Builder.Chunk = "dining"; BuildDiningDetails();
            Builder.Chunk = "parlor"; BuildParlorDetails();
            Builder.Chunk = "foyer"; BuildFoyerDetails();
            Builder.Chunk = "gallery"; BuildGalleryDetails();
            Builder.Chunk = "study"; BuildStudyDetails();
            Builder.Chunk = "billiard"; BuildBilliardDetails();
            Builder.Chunk = "cellar"; BuildCellarDetails();
            Builder.Chunk = "pantry"; BuildPantryDetails();
            Builder.Chunk = "kitchen"; BuildKitchenDetails();

            // Furniture is placed; now cut the wall mouldings, panels and pilasters around it.
            ReserveFromColliders();
            foreach (RoomDef room in Rooms) { Builder.Chunk = room.Name; BuildWalls(room); }
            foreach (RoomDef room in Rooms)
                Builder.AddCollider(room.X1, room.X2, room.Height, room.Height + 0.3f, room.Z1, room.Z2, "ceiling");

            Builder.Chunk = "foyer";
            BuildBarrier();
            BuildLights();
            BuildDust();
            BuildShafts();
            BuildWaypoints();
            BuildWindows();
            HoldingRoom.Build(Builder, m, m.WallPaint, m.WoodFloor, m.CeilingCream, new Color(1f, 0.8f, 0.55f));
            Builder.ReportOverlaps("mansion");

            List<GameObject> staticObjects = Builder.BuildStatic();

            // Only the camera's room and the rooms visible through open archways are drawn.
            culling = new RoomCulling(Builder.ChunkObjects, (x, z) => RoomAt(x, z)?.Name);
            foreach (string[] link in new[]
            {
                new[] { "ballroom", "hallway" }, new[] { "ballroom", "dining" }, new[] { "ballroom", "parlor" }, new[] { "ballroom", "foyer" },
                new[] { "hallway", "library" }, new[] { "hallway", "foyer" }, new[] { "library", "gallery" }, new[] { "library", "study" },
                new[] { "dining", "parlor" }, new[] { "dining", "pantry" }, new[] { "dining", "kitchen" }, new[] { "parlor", "foyer" },
                new[] { "gallery", "study" }, new[] { "gallery", "pantry" }, new[] { "gallery", "billiard" }, new[] { "study", "billiard" },
                new[] { "billiard", "cellar" }, new[] { "cellar", "pantry" }, new[] { "pantry", "kitchen" }
            })
                culling.Link(link[0], link[1]);

            List<NavGrid.Rect2> rects = new List<NavGrid.Rect2>();
            foreach (RoomDef room in Rooms) rects.Add(new NavGrid.Rect2(room.X1, room.X2, room.Z1, room.Z2));
            Nav = new NavGrid(-15.3f, 27.3f, -34.3f, 9.3f, rects, Colliders, 0.31f, 1.7f);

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
                case "checker":
                    mat = room.Name == "hallway" ? m.CheckerMint : room.Name == "gallery" ? m.CheckerGallery : m.MarbleChecker;
                    uv = 6.4f;
                    break;
                case "parquet": mat = m.WoodFloor; uv = 2.4f; break;
                case "oak": mat = m.WoodOak; uv = 2.2f; break;
                case "tile":
                    mat = room.Name == "cellar" ? m.StoneCellar : room.Name == "kitchen" ? m.KitchenFloor : m.MarbleDark;
                    uv = room.Name == "cellar" || room.Name == "kitchen" ? 2.4f : 3f;
                    break;
                default: mat = m.MarbleCream; uv = 4f; break;
            }
            float w = room.X2 - room.X1;
            float d = room.Z2 - room.Z1;
            Box(mat, new Vector3(room.CenterX, -0.06f, room.CenterZ), new Vector3(w, 0.12f, d), uv);
            if (room.Floor == "tile") return;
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
            // Each room has its own period colourway, joinery and wallpaper scale.
            wall = m.WallpaperGold;
            wainscot = m.WoodWalnut;
            trim = m.TrimWhite;
            uv = 2.6f;
            switch (room.Name)
            {
                case "ballroom":
                    wall = m.WallpaperGold; wainscot = m.WoodWalnut; trim = m.TrimWhite; uv = 2.9f; break;
                case "hallway":
                    wall = m.WallpaperGreen; wainscot = m.WoodDark; trim = m.TrimWhite; uv = 2.2f; break;
                case "library":
                    wall = m.WoodPanel; wainscot = m.WoodDark; trim = m.WoodWalnut; uv = 1.8f; break;
                case "dining":
                    wall = m.WallpaperRed; wainscot = m.WoodWalnut; trim = m.TrimWhite; uv = 2.5f; break;
                case "parlor":
                    wall = m.WallpaperBlue; wainscot = m.WoodWalnut; trim = m.TrimWhite; uv = 2.3f; break;
                case "foyer":
                    wall = m.FoyerPlaster; wainscot = m.PaintCream; trim = m.TrimWhite; uv = 2.6f; break;
                case "gallery":
                    wall = m.GalleryPlaster; wainscot = m.PaintCream; trim = m.TrimWhite; uv = 2.8f; break;
                case "study":
                    wall = m.WallpaperTeal; wainscot = m.WoodDark; trim = m.WoodWalnut; uv = 2.1f; break;
                case "billiard":
                    wall = m.WoodPanel; wainscot = m.WoodDark; trim = m.WoodWalnut; uv = 1.8f; break;
                case "cellar":
                    wall = m.StoneCellar; wainscot = m.WoodDark; trim = m.WoodDark; uv = 2.4f; break;
                case "pantry":
                    wall = m.PantryPlaster; wainscot = m.WoodDark; trim = m.WoodDark; uv = 2.3f; break;
                case "kitchen":
                    wall = m.KitchenPlaster; wainscot = m.TrimWhite; trim = m.WoodDark; uv = 2.6f; break;
            }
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

        // ------------------------------------------------------------ wall decor reservations

        private struct DecorReserve
        {
            public RoomDef Room;
            public string Side;
            public float A0, A1, Y0, Y1;
            public string Label;
        }

        private readonly List<DecorReserve> reserves = new List<DecorReserve>();
        private RoomCulling culling;
        private const float WallFaceOffset = 0.14f;

        private static float WallFace(RoomDef r, string side)
        {
            return side == "w" ? r.X1 + WallFaceOffset : side == "e" ? r.X2 - WallFaceOffset : side == "n" ? r.Z1 + WallFaceOffset : r.Z2 - WallFaceOffset;
        }

        /// <summary>
        /// Marks a patch of wall (along the wall and up it) as occupied. Mouldings, panel frames and
        /// pilasters are cut around it, and overlaps with openings or other decor are reported.
        /// </summary>
        private void Reserve(RoomDef room, string side, float a0, float a1, float y0, float y1, string label)
        {
            if (openings.TryGetValue(room.Name, out Dictionary<string, List<Opening>> bySide) && bySide.TryGetValue(side, out List<Opening> list))
            {
                foreach (Opening o in list)
                {
                    if (a1 > o.Start - 0.1f && a0 < o.End + 0.1f && y1 > o.Bottom - 0.02f && y0 < o.Top + 0.15f)
                        Debug.LogWarning("[ChromaHide] overlap: " + label + " blocks an opening in " + room.Name + " " + side + " (" + a0.ToString("0.00") + " to " + a1.ToString("0.00") + ")");
                }
            }
            foreach (DecorReserve r in reserves)
            {
                if (r.Room == room && r.Side == side && a1 > r.A0 + 0.03f && a0 < r.A1 - 0.03f && y1 > r.Y0 + 0.03f && y0 < r.Y1 - 0.03f)
                    Debug.LogWarning("[ChromaHide] overlap: " + label + " and " + r.Label + " in " + room.Name + " " + side + " (" + a0.ToString("0.00") + " to " + a1.ToString("0.00") + ")");
            }
            reserves.Add(new DecorReserve { Room = room, Side = side, A0 = a0, A1 = a1, Y0 = y0, Y1 = y1, Label = label });
        }

        private bool IsReserved(RoomDef room, string side, float a0, float a1, float y0, float y1)
        {
            foreach (DecorReserve r in reserves)
                if (r.Room == room && r.Side == side && a1 > r.A0 && a0 < r.A1 && y1 > r.Y0 && y0 < r.Y1) return true;
            return false;
        }

        private List<Vector2> ReservedSpans(RoomDef room, string side, float a0, float a1, float y0, float y1)
        {
            List<Vector2> spans = new List<Vector2>();
            foreach (DecorReserve r in reserves)
            {
                if (r.Room != room || r.Side != side || r.A1 <= a0 || r.A0 >= a1 || r.Y1 <= y0 || r.Y0 >= y1) continue;
                spans.Add(new Vector2(Mathf.Max(a0, r.A0), Mathf.Min(a1, r.A1)));
            }
            spans.Sort((p, q) => p.x.CompareTo(q.x));
            return spans;
        }

        /// <summary>Furniture that stands against a wall reserves that stretch of wall automatically.</summary>
        private void ReserveFromColliders()
        {
            for (int i = 0; i < Colliders.Count; i++)
            {
                BoxCollider3D c = Colliders[i];
                if (c.Tag == "door" || c.Tag == "ceiling" || c.Tag == "wall" || c.Tag == "glass" || c.Tag == "window sill") continue;
                RoomDef room = RoomAt((c.MinX + c.MaxX) * 0.5f, (c.MinZ + c.MaxZ) * 0.5f);
                if (room == null) continue;
                const float reach = 0.26f;
                string label = "furniture '" + c.Tag + "'";
                if (c.MinX - (room.X1 + WallFaceOffset) < reach) Reserve(room, "w", c.MinZ, c.MaxZ, c.MinY, c.MaxY, label);
                if ((room.X2 - WallFaceOffset) - c.MaxX < reach) Reserve(room, "e", c.MinZ, c.MaxZ, c.MinY, c.MaxY, label);
                if (c.MinZ - (room.Z1 + WallFaceOffset) < reach) Reserve(room, "n", c.MinX, c.MaxX, c.MinY, c.MaxY, label);
                if ((room.Z2 - WallFaceOffset) - c.MaxZ < reach) Reserve(room, "s", c.MinX, c.MaxX, c.MinY, c.MaxY, label);
            }
        }

        private bool WallFrame(float x, float z, float yaw, out RoomDef room, out string side, out float along)
        {
            room = RoomAt(x, z);
            side = null;
            along = 0f;
            float a = Mathf.Repeat(yaw + Mathf.PI, MathX.Tau) - Mathf.PI;
            if (Mathf.Abs(a) < 0.3f) side = "n";
            else if (Mathf.Abs(Mathf.Abs(a) - Mathf.PI) < 0.3f) side = "s";
            else if (Mathf.Abs(a - Mathf.PI * 0.5f) < 0.3f) side = "w";
            else if (Mathf.Abs(a + Mathf.PI * 0.5f) < 0.3f) side = "e";
            if (room == null || side == null) return false;
            along = side == "w" || side == "e" ? z : x;
            return true;
        }

        private static void SeatOnWall(RoomDef room, string side, float standoff, ref float x, ref float z)
        {
            float face = WallFace(room, side);
            float dir = side == "w" || side == "n" ? 1f : -1f;
            if (side == "w" || side == "e") x = face + dir * standoff;
            else z = face + dir * standoff;
        }

        private void Painting(float x, float y, float z, float yaw, float w, float h, int variant)
        {
            if (WallFrame(x, z, yaw, out RoomDef room, out string side, out float along))
            {
                Reserve(room, side, along - (w + 0.2f) * 0.5f, along + (w + 0.2f) * 0.5f, y - (h + 0.2f) * 0.5f, y + (h + 0.2f) * 0.5f, "painting");
                SeatOnWall(room, side, 0.034f, ref x, ref z);
            }
            Props.Painting(Builder, m, x, y, z, yaw, w, h, variant);
        }

        private void WallMirror(float x, float y, float z, float yaw, float w, float h)
        {
            if (WallFrame(x, z, yaw, out RoomDef room, out string side, out float along))
            {
                Reserve(room, side, along - (w + 0.12f) * 0.5f, along + (w + 0.12f) * 0.5f, y - (h + 0.12f) * 0.5f, y + (h + 0.12f) * 0.5f, "mirror");
                SeatOnWall(room, side, 0.03f, ref x, ref z);
            }
            Props.Mirror(Builder, m, x, y, z, yaw, w, h);
        }

        private void Niche(float x, float y, float z, float yaw, float width, float height)
        {
            if (WallFrame(x, z, yaw, out RoomDef room, out string side, out float along))
            {
                Reserve(room, side, along - (width + 0.3f) * 0.5f, along + (width + 0.3f) * 0.5f, y - 0.1f, y + height + 0.3f, "niche");
                SeatOnWall(room, side, 0.032f, ref x, ref z);
            }
            Props.WallNiche(Builder, m, x, y, z, yaw, width, height);
        }

        private void Sconce(float x, float y, float z, float yaw)
        {
            if (WallFrame(x, z, yaw, out RoomDef room, out string side, out float along))
            {
                Reserve(room, side, along - 0.16f, along + 0.16f, y - 0.42f, y + 0.3f, "sconce");
                SeatOnWall(room, side, -0.04f, ref x, ref z);
            }
            Props.WallSconce(Builder, m, x, y, z, yaw);
        }

        // ------------------------------------------------------------ walls

        private void BuildWall(RoomDef room, string side, List<Opening> openingList, Material wall, Material wainscot, Material trim, float wallUv)
        {
            float inset = 0.08f;
            float thickness = 0.12f;
            float face = thickness * 0.5f;
            bool horizontal = side == "n" || side == "s";
            float start = horizontal ? room.X1 : room.Z1;
            float end = horizontal ? room.X2 : room.Z2;
            float fixedPos = side == "w" ? room.X1 + inset : side == "e" ? room.X2 - inset : side == "n" ? room.Z1 + inset : room.Z2 - inset;
            float dir = side == "w" ? 1f : side == "e" ? -1f : side == "n" ? 1f : -1f;
            float h = room.Height;
            bool service = room.Name == "cellar" || room.Name == "pantry" || room.Name == "kitchen";
            bool formal = room.Name == "ballroom" || room.Name == "foyer" || room.Name == "dining" || room.Name == "gallery";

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

            void AddBox(float len, float height, float thick, float along, float y, float offset, Material mat, float uv)
            {
                Vector3 size = horizontal ? new Vector3(len, height, thick) : new Vector3(thick, height, len);
                Vector3 pos = horizontal
                    ? new Vector3(along, y, fixedPos + dir * offset)
                    : new Vector3(fixedPos + dir * offset, y, along);
                Builder.Box(mat, pos, size, uv);
            }

            // A moulding that runs along the wall, cut wherever decor or furniture occupies that height.
            void Run(float a0, float a1, float y, float height, float thick, float offset, Material mat, float uv)
            {
                if (a1 - a0 < 0.05f) return;
                float at = a0;
                foreach (Vector2 span in ReservedSpans(room, side, a0, a1, y - height * 0.5f - 0.02f, y + height * 0.5f + 0.02f))
                {
                    float cut = span.x - 0.03f;
                    if (cut > at + 0.04f) AddBox(cut - at, height, thick, (at + cut) * 0.5f, y, offset, mat, uv);
                    at = Mathf.Max(at, span.y + 0.03f);
                }
                if (a1 > at + 0.04f) AddBox(a1 - at, height, thick, (at + a1) * 0.5f, y, offset, mat, uv);
            }

            // A discrete trim piece, dropped when it would land on decor.
            void Piece(float along, float width, float y0, float y1, float thick, float offset, Material mat)
            {
                if (IsReserved(room, side, along - width * 0.5f - 0.04f, along + width * 0.5f + 0.04f, y0 - 0.04f, y1 + 0.04f)) return;
                AddBox(width, y1 - y0, thick, along, (y0 + y1) * 0.5f, offset, mat, 0.8f);
            }

            void Panel(float alongCenter, float width, float y0, float y1, Material frame)
            {
                float ph = y1 - y0;
                if (width < 0.3f || ph < 0.25f) return;
                if (IsReserved(room, side, alongCenter - width * 0.5f - 0.04f, alongCenter + width * 0.5f + 0.04f, y0 - 0.04f, y1 + 0.04f)) return;
                float yc = (y0 + y1) * 0.5f;
                float proud = face + 0.045f;
                AddBox(width, 0.05f, 0.05f, alongCenter, y0 + 0.025f, proud, frame, 0.8f);
                AddBox(width, 0.05f, 0.05f, alongCenter, y1 - 0.025f, proud, frame, 0.8f);
                AddBox(0.05f, ph, 0.05f, alongCenter - width * 0.5f + 0.025f, yc, proud, frame, 0.8f);
                AddBox(0.05f, ph, 0.05f, alongCenter + width * 0.5f - 0.025f, yc, proud, frame, 0.8f);
            }

            foreach (Vector2 seg in segments)
            {
                float len = seg.y - seg.x;
                float center = (seg.x + seg.y) * 0.5f;
                AddBox(len, h, thickness, center, h * 0.5f, 0f, wall, wallUv);
                if (horizontal) Builder.AddCollider(seg.x, seg.y, 0f, h, fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, "wall");
                else Builder.AddCollider(fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, 0f, h, seg.x, seg.y, "wall");

                // baseboard, wainscot board, chair rail, crown
                Run(seg.x, seg.y, 0.07f, 0.14f, 0.06f, face + 0.03f, trim, 0.8f);
                Run(seg.x, seg.y, 0.51f, 0.8f, 0.035f, face + 0.02f, wainscot, 1.2f);
                Run(seg.x, seg.y, 0.95f, 0.06f, 0.07f, face + 0.035f, trim, 0.8f);
                Run(seg.x, seg.y, h - 0.1f, 0.16f, 0.12f, face + 0.05f, trim, 0.8f);
                if (!service)
                {
                    Run(seg.x, seg.y, h - 0.2f, 0.055f, 0.09f, face + 0.045f, trim, 0.8f);
                    if (h > 3.4f) Run(seg.x, seg.y, 2.65f, 0.035f, 0.05f, face + 0.04f, trim, 0.8f);

                    // wainscot bays: stiles and slim frames so the lower wall is not one flat board
                    int bays = Mathf.Clamp(Mathf.RoundToInt(len / 0.95f), 1, 12);
                    for (int i = 0; i < bays; i++)
                    {
                        float bw = len / bays;
                        float cx = seg.x + (i + 0.5f) * bw;
                        if (bw > 0.55f) Panel(cx, bw - 0.12f, 0.2f, 0.9f, trim);
                        if (i > 0) Piece(seg.x + i * bw, 0.05f, 0.12f, 0.9f, 0.045f, face + 0.04f, trim);
                    }

                    // upper wall: framed panels in tiers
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
                        foreach (Vector2 tier in tiers) Panel(cx, pw - 0.2f, tier.x, tier.y, trim);
                    }

                    // frieze band under the crown in tall rooms
                    if (h > 4.0f)
                    {
                        Run(seg.x, seg.y, h - 0.46f, 0.24f, 0.04f, face + 0.03f, wainscot, 1.1f);
                        Run(seg.x, seg.y, h - 0.6f, 0.022f, 0.065f, face + 0.05f, m.Gold, 0.8f);
                    }

                    // pilasters give each room a different rhythm; none are placed at corners or openings
                    if (room.Name == "ballroom")
                    {
                        int count = Mathf.Max(1, Mathf.RoundToInt(len / 3.2f));
                        for (int i = 0; i <= count; i++)
                        {
                            float p = seg.x + len * i / count;
                            if (p < seg.x + 0.25f || p > seg.y - 0.25f) continue;
                            Piece(p, 0.12f, 0.1f, h - 0.1f, 0.1f, face + 0.04f, trim);
                        }
                    }
                    else if (len > 2.2f)
                    {
                        int count = Mathf.Clamp(Mathf.RoundToInt(len / 3.1f), 1, 4);
                        for (int i = 1; i <= count; i++)
                        {
                            float p = seg.x + len * i / (count + 1f);
                            if (IsReserved(room, side, p - 0.16f, p + 0.16f, 0.1f, h - 0.1f)) continue;
                            AddBox(0.17f, h - 0.28f, 0.1f, p, h * 0.5f, face + 0.045f, trim, 0.8f);
                            AddBox(0.24f, 0.1f, 0.13f, p, 1.02f, face + 0.06f, trim, 0.8f);
                            AddBox(0.24f, 0.1f, 0.13f, p, h - 0.34f, face + 0.06f, trim, 0.8f);
                        }
                    }
                }

                // dentil cornice in the formal rooms
                if (formal)
                {
                    int dentils = Mathf.Clamp(Mathf.RoundToInt(len / 0.36f), 2, 56);
                    for (int i = 0; i < dentils; i++)
                        Piece(seg.x + (i + 0.5f) * len / dentils, 0.085f, h - 0.3225f, h - 0.2475f, 0.085f, face + 0.07f, trim);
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
                    if (horizontal)
                    {
                        Builder.AddCollider(o.Start, o.End, 0f, o.Bottom, fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, "window sill");
                        Builder.AddCollider(o.Start, o.End, o.Bottom, o.Top, fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, "glass");
                    }
                    else
                    {
                        Builder.AddCollider(fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, 0f, o.Bottom, o.Start, o.End, "window sill");
                        Builder.AddCollider(fixedPos - thickness * 0.5f, fixedPos + thickness * 0.5f, o.Bottom, o.Top, o.Start, o.End, "glass");
                    }
                }
                foreach (float s in new[] { o.Start, o.End })
                    AddBox(0.12f, o.Top, thickness + 0.06f, s, o.Top * 0.5f, 0f, trim, 0.8f);
                AddBox(len + 0.24f, 0.13f, thickness + 0.08f, center, o.Top, 0f, trim, 0.8f);
                if (o.Kind == "door" || o.Kind == "arch")
                    AddBox(len, 0.025f, 0.5f, center, 0.0125f, 0f, m.MarbleDark, 0.8f);
            }
        }

        private void BuildWindows()
        {
            foreach (RoomDef room in Rooms)
            {
                Builder.Chunk = room.Name;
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
            Props.Staircase(Builder, m, 0f, -7.7f, 4.6f);
            Props.Sign(Builder, m, 0f, -6.95f, "PRIVATE");
            Props.Chandelier(Builder, m, 0f, 5.1f, -6.2f, 1.25f, 7.5f);
            Props.Chandelier(Builder, m, -4.6f, 5.7f, -0.5f, 0.95f, 7.5f);
            Props.Chandelier(Builder, m, 4.6f, 5.7f, -0.5f, 0.95f, 7.5f);
            foreach (Vector2 p in new[] { new Vector2(-7.15f, -11.2f), new Vector2(7.15f, -11.2f), new Vector2(-7.15f, 1.15f), new Vector2(7.15f, 1.15f) })
                Props.Column(Builder, m, p.x, p.y, 6.9f, 0.28f);
            Props.GrandPiano(Builder, m, -5.1f, -1.9f, 0.35f);
            Props.Rug(Builder, m.RugRed, -5.1f, -1.9f, 4.4f, 3.6f, 0.35f);
            Props.RoundTable(Builder, m, 4.9f, -5.6f, m.VelvetCream);
            Props.RoundTable(Builder, m, 4.6f, -2.9f, m.VelvetCream);
            Props.RoundTable(Builder, m, -4.9f, 0.7f, m.VelvetCream);

            // Side walls: a console, its vase and a painting stacked on one centre line, with sconces between.
            foreach (float z in new[] { -5.2f, -3f })
            {
                bool first = z < -4f;
                Props.ConsoleTable(Builder, m, -7.62f, z, Mathf.PI * 0.5f, 1.4f);
                Props.ConsoleTable(Builder, m, 7.62f, z, -Mathf.PI * 0.5f, 1.4f);
                Props.Vase(Builder, m, -7.62f, z, 0.89f, first ? m.CeramicWhite : m.CeramicBlue, true);
                Props.Vase(Builder, m, 7.62f, z, 0.89f, first ? m.CeramicBlue : m.CeramicWhite, true);
                Painting(-7.8f, 2.2f, z, Mathf.PI * 0.5f, 1f, 1.3f, first ? 0 : 1);
                Painting(7.8f, 2.2f, z, -Mathf.PI * 0.5f, 1f, 1.3f, first ? 2 : 3);
            }
            foreach (float z in new[] { -6.6f, -4.1f })
            {
                Sconce(-7.6f, 3f, z, Mathf.PI * 0.5f);
                Sconce(7.6f, 3f, z, -Mathf.PI * 0.5f);
            }
            WallMirror(5.5f, 2f, 1.78f, Mathf.PI, 1.6f, 2.2f);

            // Corners hold one piece each, clear of the columns and of the doorways.
            Props.Statue(Builder, m, -5.9f, -11.2f, 0.2f);
            Props.GrandfatherClock(Builder, m, 5.9f, -11.55f, 0f);
            Props.FoldingScreen(Builder, m, 5.6f, 0.55f, -0.4f);
            Props.Plant(Builder, m, -5.9f, 1.45f, 1f);
        }

        private void BuildHallwayDetails()
        {
            Props.Rug(Builder, m.RugRunnerRed, -11.5f, -1.5f, 3.4f, 11.9f);
            foreach (float z in new[] { -4.5f, 1.5f, 6f })
            {
                Props.ConsoleTable(Builder, m, -14.62f, z, Mathf.PI * 0.5f, 1.4f);
                Painting(-14.82f, 2.1f, z, Mathf.PI * 0.5f, 0.9f, 1.2f, z < 0f ? 1 : z < 3f ? 2 : 3);
            }
            Props.Vase(Builder, m, -14.62f, -4.5f, 0.89f, m.CeramicBlue, true);
            Props.Vase(Builder, m, -14.62f, 1.5f, 0.89f, m.CeramicWhite, false);
            Props.Vase(Builder, m, -14.62f, 6f, 0.89f, m.CeramicWhite, true);
            Painting(-8.18f, 2.1f, -5f, -Mathf.PI * 0.5f, 0.9f, 1.2f, 4);
            Painting(-8.18f, 2.1f, 2f, -Mathf.PI * 0.5f, 0.9f, 1.2f, 5);
            Props.GrandfatherClock(Builder, m, -14.62f, 7.45f, Mathf.PI * 0.5f);
            Props.CoatRack(Builder, m, -14.5f, -8.6f);
            Niche(-14.9f, 0.7f, -10.6f, Mathf.PI * 0.5f, 1.05f, 1.8f);
            Props.Bust(Builder, m, -14.2f, -10.6f, Mathf.PI * 0.5f, 0.9f);
            Props.UmbrellaStand(Builder, m, -14.5f, -9.3f);
            Props.Statue(Builder, m, -9.2f, -6f, -0.3f);
            Props.Plant(Builder, m, -9.1f, 7f, 0.9f);
            Props.Bench(Builder, m, -14.6f, -1.2f, Mathf.PI * 0.5f, m.VelvetGreen);
            foreach (float z in new[] { -9f, -3f, 2.5f })
                Sconce(-14.9f, 2.55f, z, Mathf.PI * 0.5f);
            Props.BooksStack(Builder, m, -14f, -12.5f);
        }

        private void BuildLibraryDetails()
        {
            Props.Rug(Builder, m.RugGreen, -11.5f, -16.4f, 6f, 7.4f);
            Props.Bookshelf(Builder, m, -14.55f, -19.4f, Mathf.PI * 0.5f, 2.4f, 2.7f);
            Props.Bookshelf(Builder, m, -14.55f, -16.7f, Mathf.PI * 0.5f, 2.4f, 2.7f);
            Props.Bookshelf(Builder, m, -14.55f, -14f, Mathf.PI * 0.5f, 2.4f, 2.7f);
            Props.Bookshelf(Builder, m, -8.55f, -19.2f, -Mathf.PI * 0.5f, 2.2f, 2.7f);
            Props.Ladder(Builder, m, -14.1f, -17.8f, Mathf.PI * 0.5f, 2.6f);
            Props.Fireplace(Builder, m, -8.54f, -16.5f, -Mathf.PI * 0.5f);
            Props.RoundTable(Builder, m, -11.4f, -16.2f, m.VelvetGreen);
            Props.Armchair(Builder, m, -9.7f, -18.6f, -0.7f, m.LeatherGreen);
            Props.Armchair(Builder, m, -9.7f, -14.2f, 2.4f, m.LeatherBrown);
            Props.Globe(Builder, m, -13.7f, -13f, 0.3f);
            Props.BooksStack(Builder, m, -13.6f, -12.9f);
            Props.BooksStack(Builder, m, -9.3f, -20f);
            Props.Vase(Builder, m, -8.6f, -12.6f, 0.9f, m.CeramicBlue, false);
            Painting(-8.2f, 2.4f, -16.5f, -Mathf.PI * 0.5f, 1.2f, 1.4f, 0);
            Props.Candelabra(Builder, m, -11.4f, 0.84f, -16.2f, 0.8f);
        }

        private void BuildDiningDetails()
        {
            Props.Rug(Builder, m.RugRed, 11.5f, -9.5f, 5.6f, 6.4f);
            Props.LongTable(Builder, m, 11.5f, -9.5f, Mathf.PI * 0.5f, 4.2f);
            Props.ChinaCabinet(Builder, m, 14.35f, -12f, -Mathf.PI * 0.5f);
            Props.Sideboard(Builder, m, 13.3f, -13.5f, 0f, 1.8f);
            Props.Chandelier(Builder, m, 11.5f, 3.22f, -9.5f, 0.72f, 4.6f);
            Painting(8.2f, 2.3f, -12f, Mathf.PI * 0.5f, 1f, 1.3f, 2);
            Painting(8.2f, 2.3f, -6.4f, Mathf.PI * 0.5f, 1f, 1.3f, 4);
            Niche(14.9f, 0.7f, -7.6f, -Mathf.PI * 0.5f, 1.05f, 1.8f);
            Props.Bust(Builder, m, 14.2f, -7.6f, -Mathf.PI * 0.5f, 0.9f);
            Props.Candelabra(Builder, m, 13.3f, 1.02f, -13.5f, 0.5f);
            Props.Plant(Builder, m, 14.2f, -6f, 0.9f);
            Sconce(14.85f, 2.6f, -6.2f, -Mathf.PI * 0.5f);
            Sconce(14.85f, 2.6f, -13f, -Mathf.PI * 0.5f);
        }

        private void BuildParlorDetails()
        {
            Props.Rug(Builder, m.RugBlue, 11.7f, -0.8f, 5.2f, 5.6f);
            Props.Fireplace(Builder, m, 14.4f, -0.5f, -Mathf.PI * 0.5f);
            Props.Sofa(Builder, m, 11.6f, -3.3f, 0f, m.VelvetBlue, 2.1f);
            Props.Armchair(Builder, m, 9.8f, -2f, Mathf.PI * 0.5f, m.VelvetBlue);
            Props.Armchair(Builder, m, 9.8f, 1f, Mathf.PI * 0.5f, m.VelvetBlue);
            Props.CoffeeTable(Builder, m, 11.9f, -0.4f);
            Props.Bookshelf(Builder, m, 8.55f, 1.25f, Mathf.PI * 0.5f, 2f, 2.2f);
            WallMirror(13.7f, 1.9f, -4.88f, 0f, 1.2f, 1.7f);
            Props.Gramophone(Builder, m, 13.6f, 3.2f, -0.4f);
            Props.Plant(Builder, m, 14.3f, 3.4f, 1f);
            Painting(14.82f, 2.2f, -3.3f, -Mathf.PI * 0.5f, 0.9f, 1.2f, 3);
            Niche(14.9f, 0.7f, 2f, -Mathf.PI * 0.5f, 1.05f, 1.8f);
            Props.Bust(Builder, m, 14.2f, 2f, -Mathf.PI * 0.5f, 0.9f);
            Sconce(8.2f, 2.5f, -3f, Mathf.PI * 0.5f);
            Sconce(8.2f, 2.5f, -4.2f, Mathf.PI * 0.5f);
        }

        private void BuildFoyerDetails()
        {
            Props.Rug(Builder, m.RugGold, 0f, 5.6f, 6.2f, 4.2f);
            Props.Chandelier(Builder, m, 0f, 4.0f, 5.6f, 0.68f, 5.0f);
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
            WallMirror(7.88f, 2f, 5f, -Mathf.PI * 0.5f, 1.2f, 1.8f);
            Props.CoatRack(Builder, m, -7.4f, 7.3f, Mathf.PI * 0.5f);
            Props.Bench(Builder, m, -3.2f, 8.4f, 0f, m.VelvetRed);
            Props.Plant(Builder, m, -7.2f, 3f, 1.15f);
            Props.Plant(Builder, m, 7.2f, 7.8f, 1.15f);
            Props.UmbrellaStand(Builder, m, -7.4f, 8.25f);
            Painting(-7.8f, 2.3f, 2.6f, Mathf.PI * 0.5f, 1f, 1.3f, 5);
            Painting(7.8f, 2.3f, 7.4f, -Mathf.PI * 0.5f, 1f, 1.3f, 0);
            Niche(-5.5f, 0.7f, 2.1f, 0f, 1.05f, 1.8f);
            Niche(5.5f, 0.7f, 2.1f, 0f, 1.05f, 1.8f);
            Props.Bust(Builder, m, -5.5f, 2.75f, 0f, 0.9f);
            Props.Bust(Builder, m, 5.5f, 2.75f, 0f, 0.9f);
            Sconce(-7.9f, 2.8f, 3.55f, Mathf.PI * 0.5f);
            Sconce(7.9f, 2.8f, 6.4f, -Mathf.PI * 0.5f);
            Sconce(-2.6f, 2.7f, 8.82f, Mathf.PI);
            Sconce(2.6f, 2.7f, 8.82f, Mathf.PI);
        }

        private void BuildGalleryDetails()
        {
            Props.Rug(Builder, m.RugRunnerBlue, 0f, -18f, 3f, 10.6f);
            foreach (float z in new[] { -14.2f, -18f, -21.8f })
                Props.Chandelier(Builder, m, 0f, 4.32f, z, 0.76f, 5.4f);
            Props.Statue(Builder, m, -6.4f, -17.4f, 0.4f);
            Props.Statue(Builder, m, -6.4f, -20.2f, -0.2f);
            Props.Statue(Builder, m, 6.4f, -15f, -0.4f);
            Props.Statue(Builder, m, 6.4f, -22.6f, 0.3f);
            Props.ChinaCabinet(Builder, m, 7.35f, -15.6f, -Mathf.PI * 0.5f);
            Props.ChinaCabinet(Builder, m, 7.35f, -22.5f, -Mathf.PI * 0.5f);
            Props.Bench(Builder, m, 0f, -16.4f, Mathf.PI * 0.5f, m.VelvetRed);
            Props.Bench(Builder, m, 0f, -20.2f, Mathf.PI * 0.5f, m.VelvetRed);
            Props.Plant(Builder, m, -7.1f, -12.7f, 1.1f);
            Props.Plant(Builder, m, 7.1f, -12.7f, 1.1f);
            foreach (float x in new[] { -6f, -2.5f, 2.5f, 6f })
                Painting(x, 2.6f, -12.14f, Mathf.PI, 1.3f, 1.7f, Mathf.Abs((int)(x * 3f)) % m.Paintings.Length);
            Painting(-7.86f, 2.6f, -17.2f, Mathf.PI * 0.5f, 1.3f, 1.7f, 1);
            Painting(-7.86f, 2.6f, -19.9f, Mathf.PI * 0.5f, 1.3f, 1.7f, 4);
            Painting(7.86f, 3.2f, -15.6f, -Mathf.PI * 0.5f, 1.2f, 1.2f, 2);
            Painting(7.86f, 3.2f, -22.5f, -Mathf.PI * 0.5f, 1.2f, 1.2f, 5);
            Sconce(-7.9f, 3f, -18.55f, Mathf.PI * 0.5f);
            Sconce(7.9f, 3f, -16.8f, -Mathf.PI * 0.5f);
            Sconce(7.9f, 3f, -21f, -Mathf.PI * 0.5f);
        }

        private void BuildStudyDetails()
        {
            Props.Rug(Builder, m.RugBlue, -11.6f, -25.5f, 4.6f, 5.6f);
            Props.Bookshelf(Builder, m, -14.55f, -28.8f, Mathf.PI * 0.5f, 2.2f, 2.7f);
            Props.Bookshelf(Builder, m, -14.55f, -26.4f, Mathf.PI * 0.5f, 2.2f, 2.7f);
            Props.Bookshelf(Builder, m, -14.55f, -24f, Mathf.PI * 0.5f, 2.2f, 2.7f);
            Props.Desk(Builder, m, -11.6f, -27.6f, 0f);
            Props.Armchair(Builder, m, -11.6f, -28.55f, 0f, m.LeatherBrown);
            Props.Fireplace(Builder, m, -8.54f, -25.3f, -Mathf.PI * 0.5f);
            Props.Armchair(Builder, m, -10.2f, -23.4f, 2.4f, m.LeatherGreen);
            Props.Globe(Builder, m, -13.6f, -22.2f, 0.3f);
            Props.BooksStack(Builder, m, -9.4f, -28.4f);
            Props.Plant(Builder, m, -9.2f, -29.45f, 0.9f);
            Painting(-8.2f, 2.4f, -25.3f, -Mathf.PI * 0.5f, 1.2f, 1.4f, 3);
            Sconce(-14.2f, 2.6f, -29.86f, 0f);
            Sconce(-8.8f, 2.6f, -29.86f, 0f);
        }

        private void BuildBilliardDetails()
        {
            Props.Rug(Builder, m.RugGreen, 0f, -29f, 6.4f, 4.6f);
            Props.BilliardTable(Builder, m, 0f, -29f, 0f);
            Props.Chandelier(Builder, m, 0f, 3.5f, -29f, 0.85f, 4.6f);
            Props.Sofa(Builder, m, 0f, -33.2f, 0f, m.VelvetRed, 2.4f);
            Props.Armchair(Builder, m, -5.8f, -26.2f, 0.9f, m.LeatherBrown);
            Props.Armchair(Builder, m, 5.8f, -26.2f, -0.9f, m.LeatherBrown);
            Props.RoundTable(Builder, m, -5.6f, -31.5f, m.VelvetGreen);
            Props.RoundTable(Builder, m, 5.6f, -31.5f, m.VelvetGreen);
            Props.ChinaCabinet(Builder, m, 7.35f, -26.2f, -Mathf.PI * 0.5f);
            Props.Sideboard(Builder, m, 7.4f, -32.6f, -Mathf.PI * 0.5f, 1.8f);
            Props.Bookshelf(Builder, m, -7.55f, -32.2f, Mathf.PI * 0.5f, 2.2f, 2.7f);
            Props.Bookshelf(Builder, m, -7.55f, -25.6f, Mathf.PI * 0.5f, 1.6f, 2.7f);
            Painting(-5.5f, 2.4f, -24.14f, Mathf.PI, 1.2f, 1.5f, 0);
            Painting(5.5f, 2.4f, -24.14f, Mathf.PI, 1.2f, 1.5f, 3);
            Sconce(-7.9f, 2.6f, -30.2f, Mathf.PI * 0.5f);
            Sconce(7.9f, 2.6f, -27.9f, -Mathf.PI * 0.5f);
        }

        private void BuildCellarDetails()
        {
            Props.WineRack(Builder, m, 13f, -33.55f, 0f, 4.2f);
            Props.WineRack(Builder, m, 17.55f, -29f, -Mathf.PI * 0.5f, 3.8f);
            foreach (Vector2 p in new[] { new Vector2(9.7f, -25.6f), new Vector2(10.55f, -26.5f), new Vector2(9.7f, -27.3f),
                new Vector2(16.9f, -25.4f), new Vector2(16.9f, -26.4f), new Vector2(15.9f, -25.8f), new Vector2(10.3f, -32.4f) })
                Props.Barrel(Builder, m, p.x, p.y);
            Props.Barrel(Builder, m, 14.1f, -31f, 1.3f);
            Props.Barrel(Builder, m, 15.6f, -31.1f, 1.3f);
            Props.RoundTable(Builder, m, 13f, -28.4f, m.VelvetCream);
            Props.Candelabra(Builder, m, 13f, 0.79f, -28.4f, 0.6f);
            Props.CrateStack(Builder, m, 16.6f, -32.8f, 0.2f);
            Props.CrateStack(Builder, m, 9.1f, -32.9f, -0.3f, 2);
            Props.PendantLamp(Builder, m, 13f, -28.4f, 2.55f, 3.4f);
            Props.PendantLamp(Builder, m, 13f, -32.2f, 2.5f, 3.4f);
        }

        private void BuildPantryDetails()
        {
            Props.LongTable(Builder, m, 11.5f, -19f, Mathf.PI * 0.5f, 3.6f);
            Props.Counter(Builder, m, 14.51f, -22.3f, -Mathf.PI * 0.5f, 2.8f);
            Props.Counter(Builder, m, 14.51f, -15.7f, -Mathf.PI * 0.5f, 2.4f);
            Props.Counter(Builder, m, 8.49f, -22.4f, Mathf.PI * 0.5f, 2.6f);
            Props.Counter(Builder, m, 8.49f, -15.4f, Mathf.PI * 0.5f, 2.2f);
            Props.Barrel(Builder, m, 9.5f, -23.0f);
            Props.CrateStack(Builder, m, 13.45f, -20.75f, 0.15f);
        }

        private void BuildKitchenDetails()
        {
            Props.Counter(Builder, m, 21f, -14.5f, 0f, 4.6f, 1.1f);
            Props.LongTable(Builder, m, 21.5f, -19.5f, 0f, 4.4f);
            Props.Stove(Builder, m, 26.45f, -14.6f, -Mathf.PI * 0.5f);
            Props.Counter(Builder, m, 26.5f, -21.6f, -Mathf.PI * 0.5f, 2.6f);
            Props.Counter(Builder, m, 26.5f, -10.5f, -Mathf.PI * 0.5f, 2.4f);
            Props.Counter(Builder, m, 20f, -23.5f, 0f, 4.4f);
            Props.Counter(Builder, m, 24.8f, -23.5f, 0f, 2.4f);
            Props.Barrel(Builder, m, 16.1f, -6.4f, 1.1f);
            Props.Barrel(Builder, m, 17f, -6.9f, 1.1f);
            Props.Barrel(Builder, m, 26.2f, -6.3f, 1.1f);
            Props.CrateStack(Builder, m, 16.4f, -22.9f, 0.3f);
            Props.CrateStack(Builder, m, 24.6f, -6.4f, -0.2f);
            Props.Bookshelf(Builder, m, 15.34f, -15.2f, Mathf.PI * 0.5f, 2.2f, 2.7f);
            Props.Bookshelf(Builder, m, 15.34f, -7.2f, Mathf.PI * 0.5f, 2.2f, 2.7f);
            Props.RoundTable(Builder, m, 19f, -9f, m.VelvetCream);
            Props.PendantLamp(Builder, m, 20.1f, -19.5f, 3.05f, 4.2f);
            Props.PendantLamp(Builder, m, 22.9f, -19.5f, 3.05f, 4.2f);
            Props.PendantLamp(Builder, m, 21f, -14.5f, 3.1f, 4.2f);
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
            RenderSettings.fogDensity = 0.0032f;
            RenderSettings.fogColor = new Color(0.085f, 0.08f, 0.075f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.44f, 0.48f, 0.60f);
            RenderSettings.ambientEquatorColor = new Color(0.40f, 0.36f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.175f, 0.17f);
            RenderSettings.ambientIntensity = 1f;

            GameObject moonGo = new GameObject("Moonlight");
            moonGo.transform.SetParent(Root, false);
            moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.55f, 0.66f, 1f);
            moon.intensity = 1f;
            moon.shadows = LightShadows.Soft;
            moon.shadowStrength = 0.85f;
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
            fill.intensity = 0.26f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 1.2f, -5f) - new Vector3(0f, 6f, 12f)).normalized);

            GameObject spotGo = new GameObject("Chandelier Light");
            spotGo.transform.SetParent(Root, false);
            spot = spotGo.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1f, 0.84f, 0.66f);
            spot.intensity = 15f;
            spot.range = 29f;
            spot.spotAngle = 112f;
            spot.innerSpotAngle = 58f;
            spot.shadows = LightShadows.Soft;
            spot.shadowStrength = 0.9f;
            spot.transform.position = new Vector3(0f, 7.1f, -6.2f);
            spot.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            Color warm = new Color(1f, 0.82f, 0.6f);
            Color candle = new Color(1f, 0.78f, 0.52f);
            AddShadowSpot(new Vector3(-13.1f, 4.15f, -18f), new Vector3(-10.5f, 0f, -15.2f), 5.5f, 9f, 76f, warm);
            AddShadowSpot(new Vector3(13.2f, 4.25f, -11.2f), new Vector3(10.3f, 0f, -8.2f), 5.2f, 9f, 78f, warm);
            AddShadowSpot(new Vector3(-11.5f, 3.55f, -4.1f), new Vector3(-11.4f, 0f, -1.1f), 4.2f, 8.5f, 80f, candle);
            AddShadowSpot(new Vector3(13.1f, 3.95f, -2.1f), new Vector3(10.9f, 0f, 0.1f), 4.2f, 8.5f, 78f, candle);

            AddDownlight(new Vector3(-4.6f, 5.3f, -0.5f), 6f, 15f, warm);
            AddDownlight(new Vector3(4.6f, 5.3f, -0.5f), 6f, 15f, warm);
            AddDownlight(new Vector3(0f, 3.3f, 5.6f), 6f, 17f, warm);
            AddDownlight(new Vector3(-11.5f, 2.9f, -3f), 2.88f, 12f, candle);
            AddDownlight(new Vector3(-11.5f, 3.1f, -16.5f), 3.36f, 13f, candle);
            AddDownlight(new Vector3(11.5f, 3f, -9.5f), 2.88f, 13f, candle);
            AddDownlight(new Vector3(11.7f, 2.9f, -0.6f), 2.64f, 11f, candle);
            AddPoint(new Vector3(0f, 3.0f, 1.0f), 3f, 13f, warm);
            AddPoint(new Vector3(-5.1f, 3.4f, -2.2f), 2.3f, 9f, candle);
            AddPoint(new Vector3(0f, 2.6f, -9.6f), 2.8f, 12f, warm);
            AddDownlight(new Vector3(0f, 3.6f, -16f), 5.04f, 13f, warm);
            AddDownlight(new Vector3(0f, 3.6f, -21f), 5.04f, 13f, warm);
            AddDownlight(new Vector3(-11.5f, 3.0f, -25.5f), 3.36f, 11f, candle);
            AddDownlight(new Vector3(0f, 3.2f, -29f), 5.4f, 13f, warm);
            AddDownlight(new Vector3(13f, 2.5f, -28.4f), 3.6f, 10f, candle);
            AddDownlight(new Vector3(13f, 2.5f, -32.2f), 3.2f, 10f, candle);
            AddDownlight(new Vector3(11.5f, 2.8f, -19f), 4.0f, 11.5f, candle);
            AddDownlight(new Vector3(21f, 3.0f, -19.5f), 3.8f, 10f, warm);
            AddDownlight(new Vector3(21f, 3.05f, -14.5f), 4.2f, 11f, warm);
            AddDownlight(new Vector3(21f, 3.2f, -9f), 4.2f, 13f, warm);
            Light fire = AddPoint(new Vector3(14f, 1f, -0.5f), 3.6f, 8f, new Color(1f, 0.5f, 0.2f));
            fireLights.Add(fire);
            fireBase.Add(3.6f);
            Light fire2 = AddPoint(new Vector3(-8.8f, 1f, -16.5f), 3.2f, 7f, new Color(1f, 0.5f, 0.2f));
            fireLights.Add(fire2);
            fireBase.Add(3.2f);
            Light fire3 = AddPoint(new Vector3(-8.8f, 1f, -25.3f), 3f, 7f, new Color(1f, 0.5f, 0.2f));
            fireLights.Add(fire3);
            fireBase.Add(3f);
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

        private Light AddDownlight(Vector3 position, float intensity, float range, Color color)
        {
            GameObject go = new GameObject("Downlight");
            go.transform.SetParent(Root, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity * 1.3f;
            light.range = range;
            light.spotAngle = 172f;
            light.innerSpotAngle = 100f;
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
            Camera view = Camera.main;
            if (culling != null && view != null) culling.Update(view.transform.position);
            float flicker = 0.85f + Mathf.Sin(time * 13.1f) * 0.08f + Mathf.Sin(time * 7.3f + 1.2f) * 0.06f;
            for (int i = 0; i < fireLights.Count; i++)
                fireLights[i].intensity = (i < fireBase.Count ? fireBase[i] : 3f) * flicker;
            if (m.Flame != null) m.Flame.SetColor("_BaseColor", new Color(1f, 0.66f, 0.32f) * (2f + flicker * 0.4f));
            if (m.Ember != null) m.Ember.SetColor("_BaseColor", new Color(1f, 0.32f, 0.08f) * (1.3f + flicker * 0.4f));
        }

        public void SetShadowQuality(string level)
        {
            bool on = level != "off";
            if (moon != null) moon.shadows = on ? LightShadows.Soft : LightShadows.None;
            if (spot != null)
            {
                spot.shadows = on ? LightShadows.Soft : LightShadows.None;
                spot.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            }
            foreach (Light roomSpot in shadowSpots)
            {
                if (roomSpot == null) continue;
                roomSpot.shadows = level == "high" ? LightShadows.Soft : LightShadows.None;
                roomSpot.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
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
            if (x > 100f) return "The Holding Room";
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
