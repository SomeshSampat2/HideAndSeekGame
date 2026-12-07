using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ChromaHide
{
    /// <summary>
    /// The Toymaker's Workshop: a compact attic workshop built around dense silhouettes,
    /// bright painted surfaces and low hiding spaces. The room is one open rectangle, but
    /// workbenches, shelves, crates and oversized toys break it into readable zones.
    /// </summary>
    public class ToymakerWorkshop : ILevelWorld
    {
        public readonly Builder Builder;
        public readonly List<BoxCollider3D> Colliders;
        public NavGrid Nav;
        public readonly List<Vector3> Waypoints = new List<Vector3>();
        public Transform Root;

        private readonly MaterialLibrary m;
        private GameObject barrier;
        private BoxCollider3D barrierCollider;
        private readonly List<Light> flickerLights = new List<Light>();
        private readonly List<float> flickerBase = new List<float>();
        private readonly List<ParticleSystem> dust = new List<ParticleSystem>();
        private readonly List<GameObject> shafts = new List<GameObject>();
        private Light moon;
        private Light keySpot;
        private readonly List<Light> shadowSpots = new List<Light>();
        private float time;

        private static readonly HiderPlan[] LevelPlans =
        {
            new HiderPlan(new Vector2(-7.8f, -4.8f), new HidingSpot(-9.25f, -6.65f, Mathf.PI * 0.35f, PoseName.Curl)),
            new HiderPlan(new Vector2(7.2f, -5.2f), new HidingSpot(9.15f, -6.55f, -Mathf.PI * 0.3f, PoseName.Curl)),
            new HiderPlan(new Vector2(-5.2f, 0.4f), new HidingSpot(-7.55f, -2.55f, Mathf.PI * 0.5f, PoseName.Curl))
        };

        private static readonly HidingSpot[] LevelAltSpots =
        {
            new HidingSpot(8.55f, 2.75f, -Mathf.PI * 0.5f, PoseName.Lie),
            new HidingSpot(-9.35f, 1.2f, Mathf.PI * 0.5f, PoseName.Curl),
            new HidingSpot(9.25f, -1.4f, -Mathf.PI * 0.5f, PoseName.Curl),
            new HidingSpot(-3.7f, -7.35f, 0f, PoseName.Lie),
            new HidingSpot(3.9f, -7.25f, 0f, PoseName.Curl),
            new HidingSpot(-1.9f, 1.85f, Mathf.PI, PoseName.Curl),
            new HidingSpot(5.8f, 5.9f, Mathf.PI, PoseName.Curl),
            new HidingSpot(-5.8f, 5.9f, Mathf.PI, PoseName.Lie)
        };

        public ToymakerWorkshop(MaterialLibrary materials, Transform root)
        {
            m = materials;
            Root = root;
            Builder = new Builder(root, materials);
            Colliders = Builder.Colliders;
        }

        public LevelDefinition Definition => LevelCatalog.Toymaker;

        public void Build()
        {
            Collision.Zones.Clear();
            Collision.Zones.Add(new Rect(-24.6f, -22.6f, 49.2f, 45.2f));

            Builder.Chunk = "hall";
            BuildShell();
            BuildFloorDetails();
            BuildWorkbenches();
            BuildStorage();
            BuildToyZones();
            BuildWallDetails();
            BuildWings();
            Builder.Chunk = "hall";
            BuildBarrier();
            BuildLights();
            BuildDust();
            BuildShafts();
            BuildWaypoints();
            HoldingRoom.Build(Builder, m, m.WoodPlywood, m.WoodToyFloor, m.CeilingCream, new Color(1f, 0.82f, 0.58f));
            Builder.ReportOverlaps("workshop");
            List<GameObject> staticObjects = Builder.BuildStatic();
            foreach (GameObject staticObject in staticObjects)
            {
                MeshRenderer renderer = staticObject.GetComponent<MeshRenderer>();
                if (renderer == null) continue;
                if (renderer.sharedMaterial == m.PlasterCream || renderer.sharedMaterial == m.CeilingCream)
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            culling = new RoomCulling(Builder.ChunkObjects, RegionAt);
            foreach (string wing in new[] { "west", "east", "north", "south" }) culling.Link("hall", wing);

            List<NavGrid.Rect2> rects = new List<NavGrid.Rect2>
            {
                new NavGrid.Rect2(-11.65f, 11.65f, -9.65f, 9.65f),
                new NavGrid.Rect2(-23.65f, -12.35f, -9.65f, 9.65f),
                new NavGrid.Rect2(12.35f, 23.65f, -9.65f, 9.65f),
                new NavGrid.Rect2(-11.65f, 11.65f, 10.35f, 21.65f),
                new NavGrid.Rect2(-11.65f, 11.65f, -21.65f, -10.35f),
                new NavGrid.Rect2(-12.4f, -11.6f, -1.5f, 0.9f),
                new NavGrid.Rect2(11.6f, 12.4f, -0.9f, 1.5f),
                new NavGrid.Rect2(-3.9f, -1.9f, 9.6f, 10.4f),
                new NavGrid.Rect2(1.9f, 3.9f, 9.6f, 10.4f),
                new NavGrid.Rect2(-0.9f, 0.9f, -10.4f, -9.6f)
            };
            Nav = new NavGrid(-24.3f, 24.3f, -22.3f, 22.3f, rects, Colliders, 0.31f, 1.7f);
        }

        private void Box(Material material, Vector3 center, Vector3 size, float uv = 1f)
        {
            Builder.Box(material, center, size, uv);
        }

        private void Rounded(Material material, Vector3 center, Vector3 size, float radius, float uv = 1f, int smoothSteps = 1)
        {
            float vertical = Mathf.Min(radius, size.y * 0.35f);
            Builder.Batch(material).RoundedBox(center, size, new Vector3(radius, vertical, radius), uv, m.BaseColor(material), smoothSteps);
        }

        private void Solid(Material material, Vector3 center, Vector3 size, string tag, float uv = 1f)
        {
            Box(material, center, size, uv);
            Builder.AddColliderCentered(center.x, center.z, size.x, size.z, size.y, tag, center.y - size.y * 0.5f);
        }

        private void Cyl(Material material, Vector3 center, float rTop, float rBottom, float height, int segments = 12)
        {
            Builder.Batch(material).Cylinder(center, rTop, rBottom, height, segments, 1f, m.BaseColor(material));
        }

        private void Sphere(Material material, Vector3 center, float radius, int segments = 12, int rings = 8)
        {
            Builder.Batch(material).Sphere(center, radius, segments, rings, m.BaseColor(material));
        }

        private const float DoorTop = 3.3f;
        private RoomCulling culling;

        private static string RegionAt(float x, float z)
        {
            if (Mathf.Abs(x) <= 12f && Mathf.Abs(z) <= 10f) return "hall";
            if (x < -12f && x > -24.5f && Mathf.Abs(z) <= 10f) return "west";
            if (x > 12f && x < 24.5f && Mathf.Abs(z) <= 10f) return "east";
            if (z > 10f && z < 22.5f && Mathf.Abs(x) <= 12f) return "north";
            if (z < -10f && z > -22.5f && Mathf.Abs(x) <= 12f) return "south";
            return null;
        }
        private float[] battenSkip;
        private List<Vector2> activeGaps = new List<Vector2>();

        private static Vector3 WallPos(bool alongX, float fixedCoord, float along, float y)
        {
            return alongX ? new Vector3(along, y, fixedCoord) : new Vector3(fixedCoord, y, along);
        }

        private static Vector3 WallSize(bool alongX, float along, float y, float depth)
        {
            return alongX ? new Vector3(along, y, depth) : new Vector3(depth, y, along);
        }

        private void BuildShell()
        {
            // ---- the central hall: floor, ceiling and roof structure
            Box(m.WoodToyFloor, new Vector3(0f, -0.035f, 0f), new Vector3(24f, 0.07f, 20f), 2.0f);
            Box(m.CeilingCream, new Vector3(0f, 4.62f, 0f), new Vector3(24f, 0.16f, 20f), 1.8f);
            Builder.AddCollider(-12f, 12f, 4.55f, 4.8f, -10f, 10f, "ceiling");

            for (int i = 0; i < 6; i++)
            {
                float z = -8.2f + i * 3.25f;
                Box(m.WoodPlywood, new Vector3(0f, 4.36f, z), new Vector3(24f, 0.24f, 0.24f), 1.2f);
            }
            foreach (float x in new[] { -10.9f, 10.9f })
            foreach (float z in new[] { -7.6f, -2.6f, 2.6f, 7.6f })
            {
                Box(m.WoodPlywood, new Vector3(x, 2.2f, z), new Vector3(0.22f, 4.4f, 0.22f), 1.2f);
                Builder.AddColliderCentered(x, z, 0.28f, 0.28f, 4.2f, "post");
            }
            foreach (float x in new[] { -8f, -4f, 0f, 4f, 8f })
                Box(m.WoodPlywood, new Vector3(x, 4.43f, 0f), new Vector3(0.18f, 0.18f, 19.8f), 1.2f);
            foreach (float x in new[] { -10.9f, 10.9f })
            foreach (float z in new[] { -7.6f, -2.6f, 2.6f, 7.6f })
            {
                Vector3 basePos = new Vector3(x, 3.55f, z);
                Builder.Batch(m.WoodPlywood).CylinderBetween(basePos, basePos + new Vector3(x < 0f ? 1.0f : -1.0f, 0.85f, 0f), 0.07f, 0.07f, 8, 1.2f, m.BaseColor(m.WoodPlywood));
            }
            foreach (float x in new[] { -5.4f, 5.4f })
            {
                Box(m.DaySky, new Vector3(x, 4.515f, -0.8f), new Vector3(3.2f, 0.025f, 1.75f), 1f);
                Box(m.WoodPlywood, new Vector3(x, 4.48f, -1.72f), new Vector3(3.45f, 0.12f, 0.12f), 1f);
                Box(m.WoodPlywood, new Vector3(x, 4.48f, 0.12f), new Vector3(3.45f, 0.12f, 0.12f), 1f);
                Box(m.WoodPlywood, new Vector3(x - 1.68f, 4.48f, -0.8f), new Vector3(0.12f, 0.12f, 1.85f), 1f);
                Box(m.WoodPlywood, new Vector3(x + 1.68f, 4.48f, -0.8f), new Vector3(0.12f, 0.12f, 1.85f), 1f);
                Box(m.WoodPlywood, new Vector3(x, 4.47f, -0.8f), new Vector3(0.1f, 0.1f, 1.7f), 1f);
            }

            // ---- walls shared by the hall and its wings carry a framed doorway and trim on both faces
            battenSkip = new[] { -7.5f, 7.5f };
            Wall(true, 10.08f, -12.12f, 12.12f, 0, new Vector2(-4.2f, -1.6f), new Vector2(1.6f, 4.2f));
            Wall(true, -10.08f, -12.12f, 12.12f, 0, new Vector2(-1.2f, 1.2f));
            battenSkip = null;
            Wall(false, -12.08f, -10.2f, 10.2f, 0, new Vector2(-1.8f, 1.2f));
            Wall(false, 12.08f, -10.2f, 10.2f, 0, new Vector2(-1.2f, 1.8f));

            // ---- the four wings
            WingShell("west", -24f, -12f, -10f, 10f);
            Wall(false, -24.08f, -10.2f, 10.2f, 1);
            Wall(true, 10.08f, -24.12f, -11.88f, -1);
            Wall(true, -10.08f, -24.12f, -11.88f, 1);

            WingShell("east", 12f, 24f, -10f, 10f);
            Wall(false, 24.08f, -10.2f, 10.2f, -1);
            Wall(true, 10.08f, 11.88f, 24.12f, -1);
            Wall(true, -10.08f, 11.88f, 24.12f, 1);

            WingShell("north", -12f, 12f, 10f, 22f);
            Wall(true, 22.08f, -12.12f, 12.12f, -1);
            Wall(false, -12.08f, 10.2f, 22.12f, 1);
            Wall(false, 12.08f, 10.2f, 22.12f, -1);

            WingShell("south", -12f, 12f, -22f, -10f);
            Wall(true, -22.08f, -12.12f, 12.12f, 1);
            Wall(false, -12.08f, -22.12f, -10.2f, 1);
            Wall(false, 12.08f, -22.12f, -10.2f, -1);
            Builder.Chunk = "hall";
        }

        private void WingShell(string name, float x1, float x2, float z1, float z2)
        {
            Builder.Chunk = name;
            float cx = (x1 + x2) * 0.5f;
            float cz = (z1 + z2) * 0.5f;
            float w = x2 - x1;
            float d = z2 - z1;
            Box(m.WoodToyFloor, new Vector3(cx, -0.035f, cz), new Vector3(w, 0.07f, d), 2.0f);
            Box(m.CeilingCream, new Vector3(cx, 4.62f, cz), new Vector3(w, 0.16f, d), 1.8f);
            Builder.AddCollider(x1, x2, 4.55f, 4.8f, z1, z2, "ceiling");
            if (w >= d)
            {
                for (float z = z1 + 1.6f; z < z2 - 0.5f; z += 3.2f) Box(m.WoodPlywood, new Vector3(cx, 4.36f, z), new Vector3(w, 0.24f, 0.24f), 1.2f);
                foreach (float x in new[] { cx - 6f, cx, cx + 6f }) Box(m.WoodPlywood, new Vector3(x, 4.43f, cz), new Vector3(0.18f, 0.18f, d - 0.2f), 1.2f);
            }
            else
            {
                for (float x = x1 + 1.6f; x < x2 - 0.5f; x += 3.2f) Box(m.WoodPlywood, new Vector3(x, 4.36f, cz), new Vector3(0.24f, 0.24f, d), 1.2f);
                foreach (float z in new[] { cz - 6f, cz, cz + 6f }) Box(m.WoodPlywood, new Vector3(cx, 4.43f, z), new Vector3(w - 0.2f, 0.18f, 0.18f), 1.2f);
            }
            Box(m.DaySky, new Vector3(cx, 4.515f, cz), new Vector3(3.2f, 0.025f, 1.75f), 1f);
            Box(m.WoodPlywood, new Vector3(cx, 4.48f, cz - 0.92f), new Vector3(3.45f, 0.12f, 0.12f), 1f);
            Box(m.WoodPlywood, new Vector3(cx, 4.48f, cz + 0.92f), new Vector3(3.45f, 0.12f, 0.12f), 1f);
            Box(m.WoodPlywood, new Vector3(cx - 1.68f, 4.48f, cz), new Vector3(0.12f, 0.12f, 1.85f), 1f);
            Box(m.WoodPlywood, new Vector3(cx + 1.68f, 4.48f, cz), new Vector3(0.12f, 0.12f, 1.85f), 1f);
        }

        /// <summary>
        /// A wall run with optional floor-level doorways. faces: +1 trims the +side face, -1 the -side
        /// face, 0 both. Doorways get walnut jambs and a header, and the wall above them stays solid.
        /// </summary>
        private void Wall(bool alongX, float fixedCoord, float a0, float a1, int faces, params Vector2[] gaps)
        {
            const float thick = 0.24f;
            const float height = 4.6f;
            List<Vector2> solids = new List<Vector2>();
            float cursor = a0;
            foreach (Vector2 g in gaps)
            {
                if (g.x > cursor) solids.Add(new Vector2(cursor, g.x));
                cursor = g.y;
            }
            if (cursor < a1) solids.Add(new Vector2(cursor, a1));

            foreach (Vector2 s in solids)
                Solid(m.PlasterToy, WallPos(alongX, fixedCoord, (s.x + s.y) * 0.5f, height * 0.5f), WallSize(alongX, s.y - s.x, height, thick), "wall", 1.2f);

            foreach (Vector2 g in gaps)
            {
                float len = g.y - g.x;
                float c = (g.x + g.y) * 0.5f;
                float lintel = height - DoorTop;
                Solid(m.PlasterToy, WallPos(alongX, fixedCoord, c, DoorTop + lintel * 0.5f), WallSize(alongX, len, lintel, thick), "wall", 1.2f);
                foreach (float edge in new[] { g.x, g.y })
                    Box(m.WoodWalnut, WallPos(alongX, fixedCoord, edge, DoorTop * 0.5f), WallSize(alongX, 0.16f, DoorTop, thick + 0.12f), 1.2f);
                Box(m.WoodWalnut, WallPos(alongX, fixedCoord, c, DoorTop + 0.07f), WallSize(alongX, len + 0.32f, 0.16f, thick + 0.12f), 1.2f);
            }

            activeGaps = new List<Vector2>(gaps);
            if (faces >= 0) Trims(alongX, fixedCoord, 1f, solids);
            if (faces <= 0) Trims(alongX, fixedCoord, -1f, solids);
        }

        private void Trims(bool alongX, float fixedCoord, float d, List<Vector2> solids)
        {
            foreach (Vector2 s in solids)
            {
                float len = s.y - s.x;
                float c = (s.x + s.y) * 0.5f;
                Box(m.ToyPaintSage, WallPos(alongX, fixedCoord + d * 0.17f, c, 0.72f), WallSize(alongX, len, 1.34f, 0.08f), 1.1f);
                Box(m.WoodPlywood, WallPos(alongX, fixedCoord + d * 0.22f, c, 1.43f), WallSize(alongX, len, 0.09f, 0.13f), 1.1f);
                Box(m.WoodPlywood, WallPos(alongX, fixedCoord + d * 0.24f, c, 0.12f), WallSize(alongX, len, 0.22f, 0.14f), 1.1f);
                float first = Mathf.Ceil((s.x + 0.35f - 1.5f) / 3f) * 3f + 1.5f;
                for (float p = first; p < s.y - 0.35f; p += 3f)
                {
                    bool blocked = battenSkip != null && System.Array.IndexOf(battenSkip, p) >= 0;
                    foreach (Vector2 g in activeGaps)
                        if (p > g.x - 0.3f && p < g.y + 0.3f) blocked = true;
                    if (blocked) continue;
                    Box(m.WoodPlywood, WallPos(alongX, fixedCoord + d * 0.2f, p, 2.95f), WallSize(alongX, 0.1f, 2.9f, 0.1f), 1.1f);
                }
            }
        }

        private void PaintCans(float x, float z)
        {
            Material[] lids = { m.Balloons[0], m.Balloons[3], m.Balloons[2], m.Balloons[1] };
            for (int i = 0; i < 4; i++)
            {
                float px = x + (i % 2) * 0.42f - 0.21f;
                float pz = z + (i / 2) * 0.42f - 0.21f;
                Cyl(m.Iron, new Vector3(px, 0.17f, pz), 0.17f, 0.17f, 0.34f, 14);
                Cyl(lids[i], new Vector3(px, 0.345f, pz), 0.15f, 0.15f, 0.02f, 14);
                Builder.Batch(m.Iron).CylinderBetween(new Vector3(px - 0.17f, 0.3f, pz), new Vector3(px + 0.17f, 0.3f, pz), 0.008f, 0.008f, 5, 1f, m.BaseColor(m.Iron));
            }
            Builder.AddColliderCentered(x, z, 1.0f, 1.0f, 0.4f, "paint cans");
        }

        private void PuppetStage(float x, float z)
        {
            Rounded(m.WoodPlywood, new Vector3(x, 0.45f, z), new Vector3(6f, 0.9f, 3f), 0.05f, 1.2f, 1);
            Builder.AddColliderCentered(x, z, 6f, 3f, 0.9f, "puppet stage");
            Box(m.WoodWalnut, new Vector3(x, 2.05f, z - 1.4f), new Vector3(5.6f, 2.3f, 0.12f), 1.2f);
            Box(m.DaySky, new Vector3(x, 2.0f, z - 1.33f), new Vector3(4.6f, 1.8f, 0.03f), 1f);
            foreach (float s in new[] { -1f, 1f })
            {
                Rounded(m.WoodWalnut, new Vector3(x + s * 2.95f, 1.9f, z + 1.35f), new Vector3(0.3f, 2.0f, 0.3f), 0.04f, 1.1f, 1);
                Box(m.Curtains[s < 0f ? 0 : 1], new Vector3(x + s * 2.35f, 1.9f, z + 1.2f), new Vector3(0.9f, 2.0f, 0.14f), 1f);
                Builder.AddColliderCentered(x + s * 2.95f, z + 1.35f, 0.3f, 0.3f, 2.0f, "post", 0.9f);
            }
            Rounded(m.WoodWalnut, new Vector3(x, 3.1f, z + 1.35f), new Vector3(6.2f, 0.5f, 0.3f), 0.05f, 1.1f, 1);
            Box(m.Gold, new Vector3(x, 3.1f, z + 1.52f), new Vector3(3.0f, 0.22f, 0.02f), 1f);
        }

        private void BuildWings()
        {
            Color warm = new Color(1f, 0.76f, 0.52f);

            // ---- west: the paint and glue room
            Builder.Chunk = "west";
            Workbench(-18f, -6.2f, 4.4f, 1.5f);
            Workbench(-18f, 6.4f, 4.4f, 1.5f);
            Workbench(-21.5f, 0.2f, 2.4f, 1.3f);
            ToyShelf(-23.3f, -5.5f, 0f, 3.4f, 2.7f);
            ToyShelf(-23.3f, 5.5f, 0f, 3.4f, 2.7f);
            CrateStack(-22.8f, -9f, 1.2f);
            CrateStack(-22.6f, 9f, 1f);
            CrateStack(-13f, -9f, 0.9f);
            TeddyBear(-16f, 0.5f, 1.4f);
            DollHouse(-16.5f, -8.2f);
            PatchworkRug(-18f, 0.2f, 6f, 4f, 707u);
            PaintCans(-14f, 8.4f);
            PaintCans(-21f, -8.6f);
            Pegboard(-18f, 9.93f, 3.3f);
            ToyDoll(-19.5f, -6.2f, 0.62f, m.Balloons[3]);
            ToyDoll(-16.5f, 6.4f, 0.62f, m.Balloons[1]);
            PendantLamp(-18f, -3f, m.Balloons[0]);
            PendantLamp(-18f, 3.5f, m.Balloons[2]);
            AddPoint(new Vector3(-18f, 2.65f, -3f), 2.4f, 10f, warm);
            AddPoint(new Vector3(-18f, 2.65f, 3.5f), 2.4f, 10f, warm);

            // ---- east: the train hall
            Builder.Chunk = "east";
            TrainSet(18f, -5f);
            PlaceTrainModel("train-locomotive-a", new Vector3(16.6f, 0.055f, -6.4f), 90f, 0.42f);
            PlaceTrainModel("train-carriage-wood", new Vector3(17.7f, 0.055f, -6.4f), 90f, 0.42f);
            PlaceTrainModel("train-carriage-box", new Vector3(18.8f, 0.055f, -6.4f), 90f, 0.42f);
            Builder.AddColliderCentered(17.7f, -6.4f, 3.2f, 0.62f, 0.72f, "toy train");
            TrainSet(19f, 5f);
            PlaceTrainModel("train-locomotive-a", new Vector3(17.6f, 0.055f, 6.4f), 90f, 0.42f);
            PlaceTrainModel("train-carriage-box", new Vector3(18.7f, 0.055f, 6.4f), 90f, 0.42f);
            Builder.AddColliderCentered(18.1f, 6.4f, 2.2f, 0.62f, 0.72f, "toy train");
            ToyShelf(23.3f, -4.5f, 0f, 3.6f, 2.7f);
            ToyShelf(23.3f, 4.5f, 0f, 3.6f, 2.7f);
            Workbench(19f, 8.4f, 3.6f, 1.2f);
            RockingHorse(14.8f, -8f);
            ToyDrum(21f, -7.6f, 1f);
            BlockCastle(14.6f, 3.9f);
            CrateStack(22.8f, -8.8f, 1.1f);
            CrateStack(22.9f, 9f, 1f);
            SpoolCluster(15f, 8.6f);
            JackInTheBox(21.5f, -0.5f);
            PatchworkRug(21f, 0f, 3.6f, 3f, 808u);
            PlaceToyModel("vehicle-racer", new Vector3(21.2f, 0.035f, -3f), 20f, 1f, true);
            PlaceToyModel("vehicle-truck", new Vector3(14.6f, 0.035f, -3.2f), -70f, 1f, true);
            PendantLamp(18f, -1.5f, m.Balloons[3]);
            AddPoint(new Vector3(18f, 2.65f, -1.5f), 2.4f, 10f, warm);
            AddPoint(new Vector3(18f, 2.65f, 6f), 2.2f, 9f, warm);

            // ---- south: the puppet atelier
            Builder.Chunk = "south";
            PuppetStage(0f, -19.5f);
            DollHouse(-8f, -11.2f);
            DollHouse(8f, -11.2f);
            ToyShelf(-11.35f, -16f, 0f, 3.6f, 2.7f);
            ToyShelf(11.35f, -16f, 0f, 3.6f, 2.7f);
            Workbench(-6.2f, -12.8f, 3.4f, 1.3f);
            Workbench(6.2f, -12.8f, 3.4f, 1.3f);
            TeddyBear(-9.2f, -14.8f, 1f);
            TeddyBear(9.2f, -18.2f, 1.2f);
            ToyDoll(-6.2f, -12.8f, 0.62f, m.Balloons[0]);
            ToyDoll(6.2f, -12.8f, 0.62f, m.Balloons[2]);
            CrateStack(-10.2f, -21f, 1f);
            CrateStack(10.2f, -21f, 1.1f);
            Props.Bench(Builder, m, -3f, -15.4f, Mathf.PI, m.VelvetGreen);
            Props.Bench(Builder, m, 3f, -15.4f, Mathf.PI, m.VelvetGreen);
            Props.Bench(Builder, m, -3f, -16.8f, Mathf.PI, m.VelvetGreen);
            Props.Bench(Builder, m, 3f, -16.8f, Mathf.PI, m.VelvetGreen);
            PatchworkRug(0f, -15.8f, 7f, 3f, 909u);
            PendantLamp(-4f, -16f, m.Balloons[5]);
            PendantLamp(4f, -16f, m.Balloons[3]);
            AddPoint(new Vector3(-4f, 2.65f, -16f), 2.4f, 10f, warm);
            AddPoint(new Vector3(4f, 2.65f, -16f), 2.4f, 10f, warm);
            AddPoint(new Vector3(0f, 2.8f, -20.4f), 2.6f, 9f, new Color(1f, 0.7f, 0.46f));

            // ---- north: the packing warehouse, with aisles between tall shelf rows
            Builder.Chunk = "north";
            foreach (float z in new[] { 14f, 18f })
            {
                ToyShelf(-8.8f, z, Mathf.PI * 0.5f, 3.6f, 2.7f);
                ToyShelf(-5f, z, Mathf.PI * 0.5f, 3.6f, 2.7f);
                ToyShelf(5f, z, Mathf.PI * 0.5f, 3.6f, 2.7f);
                ToyShelf(8.8f, z, Mathf.PI * 0.5f, 3.6f, 2.7f);
            }
            ToyShelf(-11.35f, 13f, 0f, 3.4f, 2.7f);
            ToyShelf(-11.35f, 19.5f, 0f, 3.4f, 2.7f);
            ToyShelf(11.35f, 13f, 0f, 3.4f, 2.7f);
            ToyShelf(11.35f, 19.5f, 0f, 3.4f, 2.7f);
            WrappingStation(-6.5f, 11.6f);
            WrappingStation(6.5f, 11.6f);
            CrateStack(-9f, 20.9f, 1.1f);
            CrateStack(-6.5f, 20.9f, 1f);
            CrateStack(6.5f, 20.9f, 1.1f);
            CrateStack(9.2f, 20.8f, 1.2f);
            CrateStack(0f, 20.8f, 1.3f);
            Props.Barrel(Builder, m, -11.1f, 10.75f);
            Props.Barrel(Builder, m, 11.1f, 10.75f);
            Props.GiftCluster(Builder, m, 0f, 16f, 0f, 6);
            PendantLamp(-6.5f, 16f, m.Balloons[0]);
            PendantLamp(6.5f, 16f, m.Balloons[2]);
            PendantLamp(0f, 12.6f, m.Balloons[5]);
            AddPoint(new Vector3(-6.5f, 2.65f, 16f), 2.6f, 10f, warm);
            AddPoint(new Vector3(6.5f, 2.65f, 16f), 2.6f, 10f, warm);
            AddPoint(new Vector3(0f, 2.7f, 19.8f), 2.4f, 10f, new Color(1f, 0.72f, 0.46f));
            Builder.Chunk = "hall";
        }

        private void BuildFloorDetails()
        {
            PatchworkRug(-7.7f, -5.8f, 3.8f, 2.8f, 101u);
            PatchworkRug(7.8f, -5.7f, 3.9f, 2.7f, 202u);
            PatchworkRug(0f, 5.25f, 7.6f, 4.3f, 303u);
            PatchworkRug(-5.2f, 3.0f, 2.8f, 1.7f, 404u);
            PatchworkRug(5.25f, 3.0f, 2.8f, 1.7f, 505u);
            PatchworkRug(0f, -1.1f, 4.2f, 3.5f, 606u);

            // Paint-splattered cutting paper around the central benches, deliberately
            // framed by wood so it reads as one large work surface rather than floor noise.
            Box(m.WoodPlywood, new Vector3(0f, 0.009f, -0.35f), new Vector3(8.7f, 0.014f, 7.0f), 0.7f);
            Box(m.Paper, new Vector3(0f, 0.018f, -0.35f), new Vector3(8.2f, 0.018f, 6.5f), 0.7f);
            Material[] paint = { m.Balloons[0], m.Balloons[1], m.Balloons[2], m.Balloons[3], m.Balloons[5] };
            Rng rng = new Rng(1729);
            for (int i = 0; i < 26; i++)
            {
                float x = rng.Range(-3.3f, 3.3f);
                float z = rng.Range(-3.2f, 2.35f);
                float r = rng.Range(0.022f, 0.064f);
                Cyl(paint[i % paint.Length], new Vector3(x, 0.026f, z), r, r * 0.85f, 0.008f, 10);
            }
        }

        private void PatchworkRug(float x, float z, float width, float depth, uint seed)
        {
            // A bright quilted play mat: much lighter than the mansion rugs and naturally toy-like.
            Box(m.Paper, new Vector3(x, 0.012f, z), new Vector3(width, 0.016f, depth), 0.75f);
            int cols = Mathf.Max(4, Mathf.RoundToInt(width / 0.62f));
            int rows = Mathf.Max(3, Mathf.RoundToInt(depth / 0.56f));
            float tileW = width / cols;
            float tileD = depth / rows;
            Material[] fabrics =
            {
                m.ToyPaintSage, m.VelvetCream, m.BookGold, m.Paper,
                m.ToyPaintSage, m.VelvetCream, m.Paper, m.BookGold,
                m.Paper, m.ToyPaintSage, m.VelvetCream, m.Paper
            };
            Rng rng = new Rng(seed);
            for (int row = 0; row < rows; row++)
            for (int col = 0; col < cols; col++)
            {
                Material mat = fabrics[(row * 3 + col + rng.Range(0, fabrics.Length)) % fabrics.Length];
                float px = x - width * 0.5f + (col + 0.5f) * tileW;
                float pz = z - depth * 0.5f + (row + 0.5f) * tileD;
                Box(mat, new Vector3(px, 0.026f, pz), new Vector3(tileW - 0.035f, 0.012f, tileD - 0.035f), 1f);
            }
            Box(m.WoodPlywood, new Vector3(x, 0.035f, z - depth * 0.5f), new Vector3(width + 0.08f, 0.025f, 0.055f), 1f);
            Box(m.WoodPlywood, new Vector3(x, 0.035f, z + depth * 0.5f), new Vector3(width + 0.08f, 0.025f, 0.055f), 1f);
            Box(m.WoodPlywood, new Vector3(x - width * 0.5f, 0.035f, z), new Vector3(0.055f, 0.025f, depth + 0.08f), 1f);
            Box(m.WoodPlywood, new Vector3(x + width * 0.5f, 0.035f, z), new Vector3(0.055f, 0.025f, depth + 0.08f), 1f);
        }

        private void BuildWorkbenches()
        {
            Workbench(-4.25f, -0.35f, 3.35f, 1.65f);
            Workbench(4.25f, -0.35f, 3.35f, 1.65f);
            Workbench(0f, -5.15f, 4.9f, 1.45f);
            Workbench(7.8f, 8.05f, 2.7f, 1.25f);
            Workbench(-8.0f, 8.05f, 2.5f, 1.2f);

            // Pegboards and tool rails behind the two side benches.
            Pegboard(-8.0f, 9.93f, 3.3f);
            Pegboard(7.8f, 9.93f, 3.3f);
        }

        private void Workbench(float x, float z, float width, float depth)
        {
            Rounded(m.WoodPlywood, new Vector3(x, 0.86f, z), new Vector3(width, 0.18f, depth), 0.055f, 1.1f, 1);
            Rounded(m.WoodPlywood, new Vector3(x, 0.76f, z), new Vector3(width * 0.94f, 0.08f, depth * 0.88f), 0.025f, 1.1f, 1);
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Rounded(m.WoodWalnut, new Vector3(x + sx * (width * 0.43f), 0.38f, z + sz * (depth * 0.39f)), new Vector3(0.18f, 0.76f, 0.18f), 0.035f, 1.1f, 1);
            Rounded(m.WoodWalnut, new Vector3(x, 0.29f, z), new Vector3(width * 0.82f, 0.08f, depth * 0.72f), 0.025f, 1.1f, 1);
            Box(m.WoodWalnut, new Vector3(x, 0.94f, z - depth * 0.5f), new Vector3(width + 0.04f, 0.065f, 0.065f), 1f);
            Box(m.WoodWalnut, new Vector3(x, 0.94f, z + depth * 0.5f), new Vector3(width + 0.04f, 0.065f, 0.065f), 1f);
            foreach (float face in new[] { -1f, 1f })
            {
                float faceZ = z + face * (depth * 0.5f + 0.018f);
                for (int panel = -1; panel <= 1; panel++)
                {
                    float px = x + panel * width * 0.27f;
                    Box(m.WoodOakLight, new Vector3(px, 0.56f, faceZ), new Vector3(width * 0.2f, 0.34f, 0.028f), 1f);
                    Box(m.Brass, new Vector3(px, 0.57f, faceZ + face * 0.02f), new Vector3(0.045f, 0.045f, 0.018f), 1f);
                }
            }
            Builder.AddColliderCentered(x, z, width, depth, 1.02f, "workbench");

            // Vice, paint pots, brushes and small parts on top.
            Box(m.Iron, new Vector3(x - width * 0.36f, 1.04f, z - depth * 0.3f), new Vector3(0.34f, 0.22f, 0.28f), 1f);
            Box(m.Iron, new Vector3(x - width * 0.36f, 1.19f, z - depth * 0.3f), new Vector3(0.42f, 0.06f, 0.08f), 1f);
            Material[] paints = { m.Balloons[0], m.Balloons[1], m.Balloons[2], m.Balloons[3] };
            for (int i = 0; i < 4; i++)
            {
                float px = x + width * 0.18f + i * 0.22f;
                Cyl(m.CeramicWhite, new Vector3(px, 1.02f, z + depth * 0.24f), 0.09f, 0.08f, 0.16f, 12);
                Cyl(paints[i], new Vector3(px, 1.105f, z + depth * 0.24f), 0.075f, 0.075f, 0.012f, 12);
                Builder.Batch(m.WoodPlywood).CylinderBetween(
                    new Vector3(px + 0.03f, 1.1f, z + depth * 0.22f),
                    new Vector3(px + 0.14f, 1.34f, z + depth * 0.16f), 0.012f, 0.012f, 6, 1f, m.BaseColor(m.WoodPlywood));
            }

            // Blueprint sheet, cut pieces, wheels and blocks break up the broad tabletop silhouette.
            Box(m.Paper, new Vector3(x - width * 0.08f, 0.965f, z + depth * 0.02f), new Vector3(0.95f, 0.018f, 0.58f), 1f);
            Box(m.Balloons[3], new Vector3(x - width * 0.08f, 0.978f, z + depth * 0.02f), new Vector3(0.55f, 0.008f, 0.055f), 1f);
            Box(m.Balloons[0], new Vector3(x - width * 0.2f, 0.98f, z - depth * 0.12f), new Vector3(0.07f, 0.008f, 0.28f), 1f);
            Box(m.WoodWalnut, new Vector3(x + width * 0.33f, 0.995f, z - depth * 0.22f), new Vector3(0.82f, 0.07f, 0.16f), 1f);
            Box(m.WoodWalnut, new Vector3(x + width * 0.35f, 1.065f, z - depth * 0.18f), new Vector3(0.62f, 0.07f, 0.14f), 1f);
            Cyl(m.WoodOak, new Vector3(x - width * 0.22f, 1.02f, z - depth * 0.28f), 0.12f, 0.12f, 0.06f, 14);
            Cyl(m.WoodPlywood, new Vector3(x - width * 0.22f, 1.02f, z - depth * 0.28f), 0.035f, 0.035f, 0.075f, 10);
            Box(m.Balloons[1], new Vector3(x + width * 0.05f, 1.01f, z - depth * 0.26f), new Vector3(0.22f, 0.22f, 0.22f), 1f);
            Box(m.Balloons[2], new Vector3(x + width * 0.12f, 1.0f, z - depth * 0.05f), new Vector3(0.18f, 0.18f, 0.18f), 1f);

            float hutchZ = z + depth * 0.37f;
            Rounded(m.WoodWalnut, new Vector3(x, 1.22f, hutchZ), new Vector3(width * 0.74f, 0.44f, 0.09f), 0.025f, 1f, 1);
            Box(m.WoodPlywood, new Vector3(x, 1.34f, hutchZ - 0.06f), new Vector3(width * 0.68f, 0.045f, 0.16f), 1f);
            int bins = Mathf.Max(3, Mathf.FloorToInt(width / 0.72f));
            for (int bin = 0; bin < bins; bin++)
            {
                float bx = x - width * 0.28f + bin * (width * 0.56f / Mathf.Max(1, bins - 1));
                Material binMat = m.Balloons[(bin + 1) % m.Balloons.Length];
                Rounded(binMat, new Vector3(bx, 1.08f, hutchZ - 0.18f), new Vector3(0.3f, 0.18f, 0.28f), 0.025f, 1f, 1);
                Box(m.Paper, new Vector3(bx, 1.1f, hutchZ - 0.33f), new Vector3(0.16f, 0.07f, 0.012f), 1f);
            }
        }

        private void Pegboard(float x, float z, float width)
        {
            Box(m.WoodOak, new Vector3(x, 2.45f, z), new Vector3(width, 1.3f, 0.055f), 1.2f);
            for (int i = 0; i < 8; i++)
            {
                float px = x - width * 0.42f + i * width * 0.12f;
                Box(m.Brass, new Vector3(px, 2.35f, z - 0.045f), new Vector3(0.025f, 0.025f, 0.08f), 1f);
            }
            // Simple silhouettes: saw, hammer, scissors and rulers.
            Box(m.Iron, new Vector3(x - width * 0.27f, 2.46f, z - 0.08f), new Vector3(0.08f, 0.52f, 0.025f), 1f);
            Box(m.WoodPlywood, new Vector3(x - width * 0.27f, 2.12f, z - 0.08f), new Vector3(0.12f, 0.24f, 0.04f), 1f);
            Box(m.Iron, new Vector3(x + width * 0.04f, 2.5f, z - 0.08f), new Vector3(0.08f, 0.44f, 0.025f), 1f);
            Box(m.WoodWalnut, new Vector3(x + width * 0.04f, 2.18f, z - 0.08f), new Vector3(0.12f, 0.18f, 0.045f), 1f);
            Box(m.BookGold, new Vector3(x + width * 0.3f, 2.42f, z - 0.08f), new Vector3(0.08f, 0.74f, 0.025f), 1f);
        }

        private GameObject PlaceToyModel(string model, Vector3 position, float yawDegrees, float scale, bool addCollider = false)
        {
            GameObject prefab = Resources.Load<GameObject>("Models/KenneyToyCar/" + model);
            if (prefab == null) { Debug.LogWarning("Missing toy model: " + model); return null; }
            GameObject instance = Object.Instantiate(prefab, position, Quaternion.Euler(0f, yawDegrees, 0f), Root);
            instance.name = "Toy " + model;
            instance.transform.localScale = Vector3.one * scale;
            foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = m.ToyModel;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.gameObject.layer = GameConfig.WorldLayer;
            }
            if (addCollider) Builder.AddColliderCentered(position.x, position.z, 0.9f * scale, 1.25f * scale, 0.65f * scale, "toy vehicle");
            return instance;
        }

        private GameObject PlaceTrainModel(string model, Vector3 position, float yawDegrees, float scale)
        {
            GameObject prefab = Resources.Load<GameObject>("Models/KenneyTrain/" + model);
            if (prefab == null) { Debug.LogWarning("Missing train model: " + model); return null; }
            GameObject instance = Object.Instantiate(prefab, position, Quaternion.Euler(0f, yawDegrees, 0f), Root);
            instance.name = "Train " + model;
            instance.transform.localScale = Vector3.one * scale;
            foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = m.TrainModel;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.gameObject.layer = GameConfig.WorldLayer;
            }
            return instance;
        }

        private GameObject PlaceBrickModel(string model, Vector3 position, float yawDegrees, float scale, Material material)
        {
            GameObject prefab = Resources.Load<GameObject>("Models/KenneyBrick/" + model);
            if (prefab == null) { Debug.LogWarning("Missing brick model: " + model); return null; }
            GameObject instance = Object.Instantiate(prefab, position, Quaternion.Euler(0f, yawDegrees, 0f), Root);
            instance.name = "Brick " + model;
            instance.transform.localScale = Vector3.one * scale;
            foreach (MeshRenderer renderer in instance.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.gameObject.layer = GameConfig.WorldLayer;
            }
            return instance;
        }

        private void BuildStorage()
        {
            ToyShelf(-11.35f, -4.8f, 0f, 3.4f, 2.7f);
            ToyShelf(-11.35f, 4.0f, 0f, 3.5f, 2.7f);
            ToyShelf(11.35f, -3.8f, 0f, 3.6f, 2.7f);
            ToyShelf(11.35f, 4.2f, 0f, 3.3f, 2.7f);
            CrateStack(-11f, -8.5f, 0.95f);
            CrateStack(10.0f, 5.35f, 1.05f);
            CrateStack(-10.0f, 5.35f, 0.9f);
        }

        private void ToyShelf(float x, float z, float yaw, float width, float height)
        {
            // The visual back faces the wall (or the aisle for rotated rows); contents stay chunky.
            bool west = x < 0f;
            bool rotated = Mathf.Abs(Mathf.Sin(yaw)) > 0.5f;
            float depth = 0.58f;
            Builder.Push(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw * Mathf.Rad2Deg, 0f));
            Rounded(m.WoodPlywood, new Vector3(0f, height * 0.5f, 0f), new Vector3(depth, height, width), 0.04f, 1.2f, 1);
            for (int shelf = 0; shelf < 4; shelf++)
            {
                float y = 0.35f + shelf * (height - 0.45f) / 3f;
                Rounded(m.WoodPlywood, new Vector3(west ? 0.05f : -0.05f, y, 0f), new Vector3(depth + 0.08f, 0.07f, width + 0.06f), 0.018f, 1.2f, 1);
                for (int i = 0; i < 4; i++)
                {
                    float pz = -width * 0.39f + i * width * 0.25f;
                    float px = west ? 0.22f : -0.22f;
                    Material mat = m.Balloons[(shelf + i) % m.Balloons.Length];
                    if ((i + shelf) % 3 == 0) Sphere(mat, new Vector3(px, y + 0.18f, pz), 0.15f, 10, 7);
                    else Box(mat, new Vector3(px, y + 0.16f, pz), new Vector3(0.25f, 0.25f, 0.25f), 1f);
                }
            }
            Builder.Pop();
            if (rotated) Builder.AddColliderCentered(x, z, width, depth, height, "toy shelf");
            else Builder.AddColliderCentered(x, z, depth, width, height, "toy shelf");
        }

        private void CrateStack(float x, float z, float scale)
        {
            Material[] mats = { m.WoodPlywood, m.LeatherBrown, m.Paper };
            for (int i = 0; i < 3; i++)
            {
                float ox = (i == 1 ? 0.44f : i == 2 ? -0.18f : 0f) * scale;
                float oz = (i == 2 ? 0.42f : 0f) * scale;
                float size = (0.82f - i * 0.08f) * scale;
                float y = size * 0.5f + (i == 2 ? size : 0f);
                Box(mats[i % mats.Length], new Vector3(x + ox, y, z + oz), new Vector3(size, size, size), 1.1f);
                Box(m.WoodPlywood, new Vector3(x + ox, y + size * 0.51f, z + oz), new Vector3(size * 1.04f, 0.045f, size * 1.04f), 1.1f);
            }
            Builder.AddColliderCentered(x, z, 1.75f * scale, 1.55f * scale, 1.55f * scale, "crates");
        }

        private void BuildToyZones()
        {
            BlockCastle(-6.6f, -2.1f);
            TeddyBear(-9.2f, -6.3f, 1.1f);
            DollHouse(-8.9f, -8.4f);
            TrainSet(7.7f, -5.9f);
            PlaceTrainModel("train-locomotive-a", new Vector3(6.55f, 0.055f, -7.28f), 90f, 0.42f);
            PlaceTrainModel("train-carriage-wood", new Vector3(7.65f, 0.055f, -7.28f), 90f, 0.42f);
            PlaceTrainModel("train-carriage-box", new Vector3(8.72f, 0.055f, -7.28f), 90f, 0.42f);
            Builder.AddColliderCentered(7.65f, -7.28f, 3.2f, 0.62f, 0.72f, "toy train");
            PlaceToyModel("vehicle-racer", new Vector3(7.15f, 0.035f, -5.25f), 104f, 1.0f, true);
            PlaceToyModel("vehicle-speedster", new Vector3(-4.25f, 0.97f, -0.35f), -68f, 0.54f);
            PlaceToyModel("vehicle-truck", new Vector3(11.02f, 1.34f, 4.15f), -90f, 0.43f);
            RockingHorse(8.9f, -0.2f);
            WrappingStation(-5.2f, 6.9f);
            ToyDrum(-2.9f, -6.8f, 1.0f);
            SpoolCluster(2.9f, -6.8f);
            JackInTheBox(-2.9f, 4.0f);
            Xylophone(-1.9f, 1.0f);
            ToyDoll(1.2f, 1.05f, 0.72f, m.Balloons[0]);
            ToyDoll(7.65f, 8.0f, 0.62f, m.Balloons[3]);
            ToyDoll(-8.15f, 8.0f, 0.62f, m.Balloons[1]);
            ScatteredBlocks();
            ScatteredCraftClutter();
            Props.GiftCluster(Builder, m, 4.7f, 6.65f, 0f, 7);
            Props.Confetti(Builder, m, 0f, 1.0f, 4.2f, 85, 904);
        }

        private void BlockCastle(float x, float z)
        {
            Material[] mats = { m.Balloons[0], m.Balloons[2], m.Balloons[3], m.Balloons[1], m.Balloons[5] };
            string[] pieces =
            {
                "square-hq-brick-2x2", "bevel-hq-brick-2x4", "square-hq-brick-2x2", "square-hq-brick-1x2"
            };
            float brickH = 0.114f * 2.35f;
            for (int row = 0; row < 3; row++)
            {
                int count = 4 - row;
                for (int col = 0; col < count; col++)
                {
                    float px = x + (col - (count - 1) * 0.5f) * 0.43f;
                    float pz = z + (col % 2 == 0 ? -0.1f : 0.1f);
                    string piece = row == 2 ? "square-hq-brick-slope-2x2" : pieces[(row + col) % pieces.Length];
                    PlaceBrickModel(piece, new Vector3(px, row * brickH * 0.88f, pz), (col - row) * 7f, 2.35f, mats[(row + col) % mats.Length]);
                }
            }

            // Two taller turrets make the castle read as a silhouette rather than a pile of cubes.
            foreach (float side in new[] { -1f, 1f })
            {
                float tx = x + side * 1.32f;
                for (int level = 0; level < 4; level++)
                {
                    Material mat = mats[(level + (side < 0f ? 1 : 3)) % mats.Length];
                    PlaceBrickModel(level == 3 ? "square-hq-brick-slope-2x2" : "square-hq-brick-2x2",
                        new Vector3(tx, level * brickH * 0.88f, z + 0.48f), level * 90f, 2.35f, mat);
                }
            }
            Builder.AddColliderCentered(x, z + 0.15f, 3.2f, 1.35f, 1.25f, "toy blocks");
        }

        private void TeddyBear(float x, float z, float scale)
        {
            Material fur = m.LeatherBrown;
            Sphere(fur, new Vector3(x, 0.63f * scale, z), 0.48f * scale, 14, 10);
            Sphere(fur, new Vector3(x, 1.16f * scale, z + 0.02f), 0.34f * scale, 14, 10);
            Sphere(fur, new Vector3(x - 0.25f * scale, 1.38f * scale, z), 0.13f * scale, 10, 7);
            Sphere(fur, new Vector3(x + 0.25f * scale, 1.38f * scale, z), 0.13f * scale, 10, 7);
            Sphere(m.VelvetCream, new Vector3(x, 1.09f * scale, z - 0.27f * scale), 0.15f * scale, 10, 7);
            Sphere(fur, new Vector3(x - 0.45f * scale, 0.72f * scale, z), 0.18f * scale, 10, 7);
            Sphere(fur, new Vector3(x + 0.45f * scale, 0.72f * scale, z), 0.18f * scale, 10, 7);
            Sphere(m.BlackFabric, new Vector3(x - 0.1f * scale, 1.2f * scale, z - 0.29f * scale), 0.035f * scale, 8, 6);
            Sphere(m.BlackFabric, new Vector3(x + 0.1f * scale, 1.2f * scale, z - 0.29f * scale), 0.035f * scale, 8, 6);
            Builder.AddColliderCentered(x, z, 1.0f * scale, 0.75f * scale, 1.55f * scale, "teddy");
        }

        private void DollHouse(float x, float z)
        {
            Box(m.Balloons[0], new Vector3(x, 0.75f, z), new Vector3(1.55f, 1.5f, 0.55f), 1f);
            Box(m.PlasterCream, new Vector3(x, 0.78f, z - 0.29f), new Vector3(1.3f, 1.2f, 0.05f), 1f);
            Builder.Batch(m.WoodPlywood).Push(new Vector3(x - 0.34f, 1.61f, z), Quaternion.Euler(0f, 0f, 32f), Vector3.one);
            Builder.Batch(m.WoodPlywood).Box(Vector3.zero, new Vector3(0.92f, 0.14f, 0.68f), 1f, m.BaseColor(m.WoodPlywood));
            Builder.Batch(m.WoodPlywood).Pop();
            Builder.Batch(m.WoodPlywood).Push(new Vector3(x + 0.34f, 1.61f, z), Quaternion.Euler(0f, 0f, -32f), Vector3.one);
            Builder.Batch(m.WoodPlywood).Box(Vector3.zero, new Vector3(0.92f, 0.14f, 0.68f), 1f, m.BaseColor(m.WoodPlywood));
            Builder.Batch(m.WoodPlywood).Pop();
            for (int i = -1; i <= 1; i += 2)
                Box(m.WindowGlass, new Vector3(x + i * 0.34f, 0.98f, z - 0.325f), new Vector3(0.3f, 0.36f, 0.025f), 1f);
            Box(m.WoodPlywood, new Vector3(x, 0.48f, z - 0.33f), new Vector3(0.32f, 0.58f, 0.035f), 1f);
            Builder.AddColliderCentered(x, z, 1.7f, 0.72f, 1.9f, "dollhouse");
        }

        private void TrainSet(float x, float z)
        {
            // Rectangular toy-track loop with sleeper ties and a small train.
            float w = 4.4f, d = 2.8f;
            foreach (float side in new[] { -1f, 1f })
            {
                Box(m.Iron, new Vector3(x, 0.045f, z + side * d * 0.5f), new Vector3(w, 0.035f, 0.045f), 1f);
                Box(m.Iron, new Vector3(x + side * w * 0.5f, 0.045f, z), new Vector3(0.045f, 0.035f, d), 1f);
            }
            for (int i = 0; i < 13; i++)
            {
                float px = x - w * 0.45f + i * w * 0.075f;
                Box(m.WoodPlywood, new Vector3(px, 0.025f, z - d * 0.5f), new Vector3(0.06f, 0.035f, 0.34f), 1f);
                Box(m.WoodPlywood, new Vector3(px, 0.025f, z + d * 0.5f), new Vector3(0.06f, 0.035f, 0.34f), 1f);
            }
        }

        private void RockingHorse(float x, float z)
        {
            Sphere(m.WoodWalnut, new Vector3(x, 0.72f, z), 0.34f, 12, 8);
            Builder.Batch(m.WoodWalnut).Push(new Vector3(x + 0.24f, 1.02f, z), Quaternion.Euler(0f, 0f, -28f), Vector3.one);
            Builder.Batch(m.WoodWalnut).Box(Vector3.zero, new Vector3(0.2f, 0.58f, 0.2f), 1f, m.BaseColor(m.WoodWalnut));
            Builder.Batch(m.WoodWalnut).Pop();
            Sphere(m.WoodWalnut, new Vector3(x + 0.38f, 1.27f, z), 0.2f, 12, 8);
            Box(m.BlackFabric, new Vector3(x - 0.05f, 0.95f, z), new Vector3(0.45f, 0.08f, 0.36f), 1f);
            foreach (float sx in new[] { -0.22f, 0.22f })
            foreach (float sz in new[] { -0.16f, 0.16f })
                Builder.Batch(m.WoodPlywood).CylinderBetween(new Vector3(x + sx, 0.56f, z + sz), new Vector3(x + sx * 1.2f, 0.08f, z + sz * 1.3f), 0.035f, 0.03f, 8, 1f, m.BaseColor(m.WoodPlywood));
            Box(m.WoodPlywood, new Vector3(x, 0.08f, z - 0.28f), new Vector3(1.15f, 0.09f, 0.08f), 1f);
            Box(m.WoodPlywood, new Vector3(x, 0.08f, z + 0.28f), new Vector3(1.15f, 0.09f, 0.08f), 1f);
            Builder.AddColliderCentered(x, z, 1.25f, 0.72f, 1.35f, "rocking horse");
        }

        private void WrappingStation(float x, float z)
        {
            Box(m.Paper, new Vector3(x, 0.55f, z), new Vector3(2.6f, 0.12f, 1.0f), 0.8f);
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Box(m.WoodPlywood, new Vector3(x + sx * 1.1f, 0.27f, z + sz * 0.38f), new Vector3(0.11f, 0.54f, 0.11f), 1f);
            Builder.AddColliderCentered(x, z, 2.7f, 1.1f, 0.75f, "wrapping table");
            Material[] rolls = { m.Balloons[0], m.Balloons[1], m.Balloons[2], m.Balloons[3], m.Bunting[4] };
            for (int i = 0; i < rolls.Length; i++)
                Cyl(rolls[i], new Vector3(x - 0.85f + i * 0.42f, 0.72f, z), 0.08f, 0.08f, 1.25f, 12);
        }

        private void ToyDrum(float x, float z, float scale)
        {
            Cyl(m.Balloons[0], new Vector3(x, 0.34f * scale, z), 0.38f * scale, 0.38f * scale, 0.55f * scale, 18);
            Cyl(m.CeramicWhite, new Vector3(x, 0.63f * scale, z), 0.39f * scale, 0.39f * scale, 0.045f * scale, 18);
            Cyl(m.CeramicWhite, new Vector3(x, 0.05f * scale, z), 0.39f * scale, 0.39f * scale, 0.045f * scale, 18);
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * MathX.Tau;
                float px = x + Mathf.Cos(a) * 0.39f * scale;
                float pz = z + Mathf.Sin(a) * 0.39f * scale;
                Box(m.Gold, new Vector3(px, 0.34f * scale, pz), new Vector3(0.045f * scale, 0.46f * scale, 0.045f * scale), 1f);
            }
            Builder.Batch(m.WoodPlywood).CylinderBetween(new Vector3(x - 0.38f * scale, 0.72f * scale, z - 0.2f * scale), new Vector3(x + 0.28f * scale, 0.95f * scale, z + 0.18f * scale), 0.018f, 0.018f, 7, 1f, m.BaseColor(m.WoodPlywood));
            Sphere(m.WoodPlywood, new Vector3(x + 0.3f * scale, 0.96f * scale, z + 0.19f * scale), 0.055f * scale, 8, 6);
            Builder.AddColliderCentered(x, z, 0.85f * scale, 0.85f * scale, 0.72f * scale, "toy drum");
        }

        private void SpoolCluster(float x, float z)
        {
            Material[] threads = { m.Balloons[0], m.Balloons[2], m.Balloons[3] };
            for (int i = 0; i < 3; i++)
            {
                float px = x + (i - 1) * 0.44f;
                float pz = z + (i == 1 ? 0.24f : 0f);
                Cyl(m.WoodOak, new Vector3(px, 0.09f, pz), 0.2f, 0.2f, 0.08f, 14);
                Cyl(threads[i], new Vector3(px, 0.3f, pz), 0.14f, 0.14f, 0.36f, 14);
                Cyl(m.WoodOak, new Vector3(px, 0.51f, pz), 0.2f, 0.2f, 0.08f, 14);
            }
            Builder.AddColliderCentered(x, z, 1.35f, 0.72f, 0.58f, "thread spools");
        }

        private void JackInTheBox(float x, float z)
        {
            Box(m.Balloons[3], new Vector3(x, 0.28f, z), new Vector3(0.62f, 0.56f, 0.62f), 1f);
            Box(m.Gold, new Vector3(x, 0.31f, z - 0.32f), new Vector3(0.38f, 0.08f, 0.035f), 1f);
            Box(m.Balloons[2], new Vector3(x, 0.6f, z), new Vector3(0.66f, 0.08f, 0.66f), 1f);
            Cyl(m.Balloons[0], new Vector3(x, 0.84f, z), 0.09f, 0.13f, 0.42f, 10);
            Sphere(m.CeramicWhite, new Vector3(x, 1.12f, z), 0.18f, 12, 8);
            Sphere(m.BlackFabric, new Vector3(x - 0.06f, 1.15f, z - 0.15f), 0.022f, 8, 5);
            Sphere(m.BlackFabric, new Vector3(x + 0.06f, 1.15f, z - 0.15f), 0.022f, 8, 5);
            Builder.AddColliderCentered(x, z, 0.72f, 0.72f, 1.2f, "jack in the box");
        }

        private void Xylophone(float x, float z)
        {
            // Table-top xylophone on the central bench.
            float y = 1.02f;
            Box(m.WoodPlywood, new Vector3(x, y, z), new Vector3(1.15f, 0.06f, 0.42f), 1f);
            Material[] keys = { m.Balloons[0], m.Balloons[5], m.Balloons[2], m.Balloons[1], m.Balloons[3], m.Balloons[6] };
            for (int i = 0; i < keys.Length; i++)
            {
                float px = x - 0.43f + i * 0.17f;
                Box(keys[i], new Vector3(px, y + 0.055f, z), new Vector3(0.13f, 0.045f, 0.36f - i * 0.025f), 1f);
            }
            Builder.Batch(m.WoodPlywood).CylinderBetween(new Vector3(x - 0.55f, y + 0.1f, z - 0.28f), new Vector3(x - 0.18f, y + 0.18f, z + 0.2f), 0.012f, 0.012f, 6, 1f, m.BaseColor(m.WoodPlywood));
            Sphere(m.Balloons[0], new Vector3(x - 0.16f, y + 0.19f, z + 0.22f), 0.04f, 8, 6);
        }

        private void ToyDoll(float x, float z, float scale, Material dress)
        {
            // A small unfinished doll: the same blank-body language as the player, but clearly a toy.
            float baseY = 0.96f;
            Cyl(dress, new Vector3(x, baseY + 0.18f * scale, z), 0.12f * scale, 0.18f * scale, 0.36f * scale, 10);
            Sphere(m.CeramicWhite, new Vector3(x, baseY + 0.45f * scale, z), 0.14f * scale, 12, 8);
            Builder.Batch(m.CeramicWhite).CylinderBetween(new Vector3(x - 0.12f * scale, baseY + 0.29f * scale, z), new Vector3(x - 0.28f * scale, baseY + 0.1f * scale, z + 0.03f), 0.028f * scale, 0.024f * scale, 7, 1f, m.BaseColor(m.CeramicWhite));
            Builder.Batch(m.CeramicWhite).CylinderBetween(new Vector3(x + 0.12f * scale, baseY + 0.29f * scale, z), new Vector3(x + 0.28f * scale, baseY + 0.1f * scale, z + 0.03f), 0.028f * scale, 0.024f * scale, 7, 1f, m.BaseColor(m.CeramicWhite));
        }

        private void ScatteredBlocks()
        {
            Material[] mats = { m.Balloons[0], m.Balloons[1], m.Balloons[2], m.Balloons[3], m.Balloons[5], m.BookGold };
            string[] pieces =
            {
                "square-hq-brick-2x2", "square-hq-brick-1x2", "bevel-hq-brick-2x4",
                "square-hq-brick-slope-2x2", "square-hq-brick-2x4", "square-hq-plate-2x4"
            };
            Vector2[] spots =
            {
                new Vector2(-4.6f, -5.7f), new Vector2(-4.2f, -5.2f), new Vector2(4.4f, -3.2f),
                new Vector2(5.0f, -2.8f), new Vector2(-4.8f, -0.6f), new Vector2(4.6f, 0.2f),
                new Vector2(-1.8f, -7.5f), new Vector2(1.8f, -7.3f), new Vector2(-9.8f, 0.4f),
                new Vector2(9.8f, 3.1f), new Vector2(-3.8f, 5.6f), new Vector2(3.8f, 5.5f)
            };
            Rng rng = new Rng(4815);
            for (int i = 0; i < spots.Length; i++)
            {
                float scale = rng.Range(1.45f, 2.15f);
                PlaceBrickModel(pieces[i % pieces.Length], new Vector3(spots[i].x, 0.018f, spots[i].y),
                    rng.Range(0f, 180f), scale, mats[i % mats.Length]);
            }
            for (int i = 0; i < 18; i++)
            {
                float x = rng.Range(-10.2f, 10.2f);
                float z = rng.Range(-8.2f, 8.2f);
                if (Mathf.Abs(x) < 1.0f && z > -7f && z < 7.8f) x += x < 0f ? -1.4f : 1.4f;
                float scale = rng.Range(1.35f, 2.05f);
                PlaceBrickModel(pieces[(i + 2) % pieces.Length], new Vector3(x, 0.018f, z),
                    rng.Range(0f, 180f), scale, mats[(i + 3) % mats.Length]);
            }
        }

        private void ScatteredCraftClutter()
        {
            // Small non-blocking craft debris: paper offcuts, crayons, buttons and wooden wheels.
            // These stay collision-free, but they break the large floor reads at mobile distance.
            Material[] bright = { m.Balloons[0], m.Balloons[1], m.Balloons[2], m.Balloons[3], m.Balloons[5], m.BookGold };
            Rng rng = new Rng(9241u);
            for (int i = 0; i < 176; i++)
            {
                float x = rng.Range(-10.6f, 10.6f);
                float z = rng.Range(-8.6f, 8.6f);
                // Keep the main walking lanes and the centres of the workbenches readable.
                if (Mathf.Abs(x) < 4.2f && z > -3.4f && z < 1.6f && i % 3 != 0) continue;
                if (Mathf.Abs(x) < 1.0f && z > -7.5f && z < 7.8f) continue;
                int kind = i % 4;
                float yaw = rng.Range(0f, 180f);
                if (kind == 0)
                {
                    Material mat = rng.Next() < 0.55f ? m.Paper : bright[i % bright.Length];
                    Vector3 pos = new Vector3(x, 0.026f, z);
                    Vector3 size = new Vector3(rng.Range(0.13f, 0.34f), 0.006f, rng.Range(0.08f, 0.24f));
                    Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                    Builder.Batch(mat).Box(pos, size, rot, 1f, m.BaseColor(mat));
                }
                else if (kind == 1)
                {
                    Material mat = bright[i % bright.Length];
                    Vector3 a = new Vector3(x, 0.045f, z);
                    Vector3 dir = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, Mathf.Sin(yaw * Mathf.Deg2Rad));
                    Builder.Batch(mat).CylinderBetween(a - dir * 0.11f, a + dir * 0.11f, 0.017f, 0.017f, 8, 1f, m.BaseColor(mat), false);
                    Builder.Batch(m.WoodPlywood).CylinderBetween(a + dir * 0.11f, a + dir * 0.16f, 0.017f, 0.004f, 8, 1f, m.BaseColor(m.WoodPlywood), false);
                }
                else if (kind == 2)
                {
                    Material mat = bright[i % bright.Length];
                    float r = rng.Range(0.035f, 0.06f);
                    Cyl(mat, new Vector3(x, 0.03f, z), r, r, 0.018f, 12);
                    Cyl(m.BlackFabric, new Vector3(x - r * 0.28f, 0.041f, z), r * 0.09f, r * 0.09f, 0.004f, 6);
                    Cyl(m.BlackFabric, new Vector3(x + r * 0.28f, 0.041f, z), r * 0.09f, r * 0.09f, 0.004f, 6);
                }
                else
                {
                    float r = rng.Range(0.055f, 0.085f);
                    Cyl(m.WoodPlywood, new Vector3(x, 0.035f, z), r, r, 0.025f, 14);
                    Cyl(m.Brass, new Vector3(x, 0.05f, z), r * 0.22f, r * 0.22f, 0.008f, 10);
                }
            }
        }

        private void BuildWallDetails()
        {
            WorkshopWindow(-5.8f, 9.93f, Mathf.PI);
            WorkshopWindow(0f, 9.93f, Mathf.PI);
            WorkshopWindow(5.8f, 9.93f, Mathf.PI);
            // Framed sketches/blueprints on the south wall.
            for (int i = 0; i < 4; i++)
            {
                float x = -7.2f + i * 4.8f;
                Box(m.WoodPlywood, new Vector3(x, 2.45f, -9.88f), new Vector3(1.15f, 0.9f, 0.08f), 1f);
                Box(m.Paper, new Vector3(x, 2.45f, -9.82f), new Vector3(0.96f, 0.72f, 0.025f), 1f);
                Box(i % 2 == 0 ? m.Balloons[3] : m.Balloons[0], new Vector3(x, 2.45f, -9.8f), new Vector3(0.5f, 0.08f, 0.015f), 1f);
                Box(i % 2 == 0 ? m.Balloons[1] : m.Balloons[2], new Vector3(x, 2.28f, -9.8f), new Vector3(0.34f, 0.07f, 0.015f), 1f);
            }
            Props.Bunting(Builder, m, new Vector3(-10.8f, 3.65f, -8.8f), new Vector3(10.8f, 3.65f, -8.8f), 0.75f, 22);
            Props.Bunting(Builder, m, new Vector3(-10.8f, 3.5f, 6.2f), new Vector3(10.8f, 3.5f, 6.2f), 0.65f, 22);
        }

        private void WorkshopWindow(float x, float z, float yaw)
        {
            Box(m.DaySky, new Vector3(x, 2.65f, z + 0.01f), new Vector3(1.65f, 1.35f, 0.025f), 1f);
            Box(m.WindowGlass, new Vector3(x, 2.65f, z - 0.025f), new Vector3(1.65f, 1.35f, 0.018f), 1f);
            Box(m.WoodPlywood, new Vector3(x, 2.65f, z - 0.045f), new Vector3(1.82f, 0.09f, 0.08f), 1f);
            Box(m.WoodPlywood, new Vector3(x, 2.65f, z - 0.045f), new Vector3(0.09f, 1.52f, 0.08f), 1f);
            Box(m.WoodPlywood, new Vector3(x, 1.94f, z - 0.06f), new Vector3(1.95f, 0.12f, 0.16f), 1f);
            Box(m.WoodPlywood, new Vector3(x, 3.36f, z - 0.06f), new Vector3(1.95f, 0.12f, 0.16f), 1f);
        }

        private void BuildBarrier()
        {
            barrier = new GameObject("Toy Rope Barrier");
            barrier.transform.SetParent(Root, false);
            barrier.layer = GameConfig.WorldLayer;
            MeshBuilder mb = new MeshBuilder();
            Material[] ropeMats = { m.Balloons[0], m.Balloons[2], m.Balloons[3], m.Balloons[1] };

            // Brass posts every two metres keep the prep area legible without turning it into a wall.
            for (int i = 0; i <= 12; i++)
            {
                float x = -11.5f + i * (23f / 12f);
                mb.Cylinder(new Vector3(x, 0.55f, 0f), 0.035f, 0.05f, 1.1f, 10, 1f, m.BaseColor(m.Brass));
                mb.Sphere(new Vector3(x, 1.13f, 0f), 0.06f, 10, 7, m.BaseColor(m.Brass));
                mb.Cylinder(new Vector3(x, 0.055f, 0f), 0.13f, 0.15f, 0.07f, 12, 1f, m.BaseColor(m.Brass));
            }

            for (int span = 0; span < 12; span++)
            {
                float x1 = -11.5f + span * (23f / 12f);
                float x2 = -11.5f + (span + 1) * (23f / 12f);
                Color rope = m.BaseColor(ropeMats[span % ropeMats.Length]);
                Vector3 prev = new Vector3(x1, 1.04f, 0f);
                for (int j = 1; j <= 8; j++)
                {
                    float t = j / 8f;
                    Vector3 p = MathX.Bezier(new Vector3(x1, 1.04f, 0f), new Vector3((x1 + x2) * 0.5f, 0.82f, 0f), new Vector3(x2, 1.04f, 0f), t);
                    mb.CylinderBetween(prev, p, 0.026f, 0.026f, 8, 1f, rope, false);
                    prev = p;
                }
                if (span % 2 == 0)
                {
                    float mid = (x1 + x2) * 0.5f;
                    mb.Box(new Vector3(mid, 0.76f, 0f), new Vector3(0.3f, 0.34f, 0.028f), 1f, rope);
                }
            }

            Mesh mesh = mb.Build("toy rope barrier");
            barrier.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = barrier.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = m.VertexColored;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            barrier.transform.position = new Vector3(0f, 0f, 2.4f);
            barrierCollider = new BoxCollider3D(-11.7f, 11.7f, 0f, 1.28f, 2.27f, 2.53f, "player-barrier");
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
            RenderSettings.fogDensity = 0.0035f;
            RenderSettings.fogColor = new Color(0.16f, 0.15f, 0.14f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.46f, 0.48f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.37f, 0.31f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.16f, 0.13f);
            RenderSettings.ambientIntensity = 1f;
            DynamicGI.UpdateEnvironment();

            GameObject moonGo = new GameObject("Workshop Daylight");
            moonGo.transform.SetParent(Root, false);
            moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.95f, 0.88f, 0.76f);
            moon.intensity = 1f;
            moon.shadows = LightShadows.None;
            moon.shadowStrength = 0.3f;
            moon.shadowBias = 0.025f;
            moon.shadowNormalBias = 0.34f;
            moonGo.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 1f, 0f) - new Vector3(-5f, 10f, 14f)).normalized);

            GameObject fillGo = new GameObject("Workshop Warm Fill");
            fillGo.transform.SetParent(Root, false);
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(1f, 0.94f, 0.82f);
            fill.intensity = 0.5f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 1.1f, 1.2f) - new Vector3(-2.5f, 5.5f, -9f)).normalized);

            GameObject spotGo = new GameObject("Workshop Lamp");
            spotGo.transform.SetParent(Root, false);
            keySpot = spotGo.AddComponent<Light>();
            keySpot.type = LightType.Spot;
            keySpot.color = new Color(1f, 0.82f, 0.58f);
            keySpot.intensity = 13f;
            keySpot.range = 22f;
            keySpot.spotAngle = 112f;
            keySpot.innerSpotAngle = 60f;
            keySpot.shadows = LightShadows.Soft;
            keySpot.transform.position = new Vector3(0f, 4.25f, 0.5f);
            keySpot.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            PendantLamp(-5.2f, 1.9f, m.Balloons[0]);
            PendantLamp(5.2f, 1.9f, m.Balloons[2]);
            PendantLamp(0f, -3.4f, m.Balloons[5]);
            AddPoint(new Vector3(-5.2f, 2.65f, 1.9f), 2.6f, 10f, new Color(1f, 0.72f, 0.48f));
            AddPoint(new Vector3(5.2f, 2.65f, 1.9f), 2.5f, 10f, new Color(1f, 0.78f, 0.52f));
            AddPoint(new Vector3(0f, 2.7f, -3.4f), 2.2f, 10f, new Color(1f, 0.76f, 0.5f));
            AddPoint(new Vector3(-8.8f, 2.4f, -6.3f), 2.6f, 8f, new Color(1f, 0.7f, 0.48f));
            AddPoint(new Vector3(8.0f, 2.4f, -5.8f), 2.4f, 8f, new Color(0.95f, 0.86f, 0.72f));
            AddPoint(new Vector3(0f, 2.8f, 6.9f), 2.1f, 9f, new Color(1f, 0.72f, 0.42f));
        }

        private void PendantLamp(float x, float z, Material shade)
        {
            Builder.Batch(m.Brass).CylinderBetween(new Vector3(x, 4.55f, z), new Vector3(x, 3.18f, z), 0.012f, 0.012f, 7, 1f, m.BaseColor(m.Brass));
            Cyl(shade, new Vector3(x, 3.03f, z), 0.16f, 0.38f, 0.3f, 18);
            Cyl(m.Brass, new Vector3(x, 3.21f, z), 0.09f, 0.12f, 0.08f, 14);
            Sphere(m.CeramicWhite, new Vector3(x, 2.86f, z), 0.09f, 10, 7);
        }

        private void AddPoint(Vector3 position, float intensity, float range, Color color)
        {
            intensity *= 1.2f;
            GameObject go = new GameObject("Workshop Point");
            go.transform.SetParent(Root, false);
            go.transform.position = position;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            flickerLights.Add(light);
            flickerBase.Add(intensity);
        }

        private void BuildDust()
        {
            CreateDust(new Vector3(0f, 2.1f, 0.5f), new Vector3(18f, 3.2f, 14f), 70);
        }

        private void CreateDust(Vector3 center, Vector3 size, int maxParticles)
        {
            GameObject go = new GameObject("Workshop Dust");
            go.transform.SetParent(Root, false);
            go.transform.position = center;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = 8f;
            main.startSpeed = 0.015f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.055f);
            main.startColor = new Color(1f, 0.86f, 0.66f, 0.22f);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = maxParticles / 8f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.material = m.Dust;
            renderer.maxParticleSize = 0.035f;
            dust.Add(ps);
        }

        private void BuildShafts()
        {
            foreach (float x in new[] { -5.8f, 0f, 5.8f })
            {
                GameObject go = new GameObject("Workshop Light Shaft");
                go.transform.SetParent(Root, false);
                go.transform.position = new Vector3(x, 2.15f, 7.2f);
                go.transform.rotation = Quaternion.Euler(24f, 0f, 0f);
                Mesh mesh = new Mesh
                {
                    vertices = new[]
                    {
                        new Vector3(-0.7f, -1.8f, 0f), new Vector3(0.7f, -1.8f, 0f),
                        new Vector3(0.45f, 1.2f, 0f), new Vector3(-0.45f, 1.2f, 0f)
                    },
                    uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) },
                    triangles = new[] { 0, 1, 2, 0, 2, 3 }
                };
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

        private void BuildWaypoints()
        {
            Vector2[] pts =
            {
                new Vector2(0f, 7f), new Vector2(0f, 4.1f), new Vector2(-2.8f, 2.8f), new Vector2(2.8f, 2.8f),
                new Vector2(-4.8f, 0f), new Vector2(4.8f, 0f), new Vector2(0f, -2.2f), new Vector2(-3f, -4.7f),
                new Vector2(3f, -4.7f), new Vector2(-7f, -4.2f), new Vector2(7f, -4.2f), new Vector2(-8.8f, -7f),
                new Vector2(8.7f, -7f), new Vector2(-8.7f, 1.2f), new Vector2(8.7f, 1.2f), new Vector2(-7f, 5.4f),
                new Vector2(7f, 5.4f), new Vector2(0f, 0.8f)
            };
            foreach (Vector2 p in pts) Waypoints.Add(new Vector3(p.x, 0f, p.y));
        }

        public void Update(float dt)
        {
            time += dt;
            Camera view = Camera.main;
            if (culling != null && view != null) culling.Update(view.transform.position);
            float flicker = 0.92f + Mathf.Sin(time * 5.7f) * 0.04f + Mathf.Sin(time * 11.3f + 0.8f) * 0.025f;
            for (int i = 0; i < flickerLights.Count; i++)
                if (flickerLights[i] != null) flickerLights[i].intensity = flickerBase[i] * flicker;
        }

        public void SetShadowQuality(string level)
        {
            bool on = level != "off";
            if (moon != null)
            {
                // Daylight is a shadowless ambient wash here; the pendant spot and accent
                // lights carry the contact shadows so the attic never returns to a night look.
                moon.shadows = LightShadows.None;
            }
            if (keySpot != null)
            {
                keySpot.shadows = on ? LightShadows.Soft : LightShadows.None;
                keySpot.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh;
            }
            foreach (Light light in shadowSpots)
            {
                if (light == null) continue;
                light.shadows = level == "high" ? LightShadows.Soft : LightShadows.None;
                light.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            }
        }

        public void SetAtmosphere(bool on)
        {
            foreach (ParticleSystem ps in dust) if (ps != null) ps.gameObject.SetActive(on);
            foreach (GameObject shaft in shafts) if (shaft != null) shaft.SetActive(on);
        }

        public string SurfaceAt(float x, float z)
        {
            if (x > -9.8f && x < -5.6f && z > -7.5f && z < -4.1f) return "rug";
            if (x > 5.6f && x < 10f && z > -7.3f && z < -4.1f) return "rug";
            if (x > -2.4f && x < 2.4f && z > 5.4f && z < 8.2f) return "rug";
            // The paint-splattered cutting paper softens footsteps around the central bench.
            if (x > -3.7f && x < 3.7f && z > -1.5f && z < 3.1f) return "rug";
            if (x > -21f && x < -15f && z > -1.8f && z < 2.2f) return "rug";
            if (x > 19.2f && x < 22.8f && z > -1.5f && z < 1.5f) return "rug";
            if (x > -3.5f && x < 3.5f && z > -17.3f && z < -14.3f) return "rug";
            return "wood";
        }

        public string ZoneLabelAt(float x, float z)
        {
            if (x > 100f) return "The Holding Room";
            if (x < -12f) return "The Paint & Glue Room";
            if (x > 12f) return "The Train Hall";
            if (z > 10f) return "The Packing Warehouse";
            if (z < -10f) return "The Puppet Atelier";
            if (z > 5.1f) return "The Packing Nook";
            if (z > 2.35f) return "The Wrapping Floor";
            if (x < -5f && z < -3.5f) return "The Doll Corner";
            if (x > 5f && z < -3.5f) return "The Train Rug";
            if (x < -4.8f && z >= -3.5f) return "The Block Castle";
            if (x > 4.8f && z >= -3.5f) return "The Toy Shelves";
            if (z < -5.8f) return "The Back Wall";
            return "The Worktables";
        }

        public List<BoxCollider3D> GetColliders() { return Colliders; }
        public NavGrid GetNav() { return Nav; }
        public List<Vector3> GetWaypoints() { return Waypoints; }
        public Vector3 GetPlayerSpawn() { return new Vector3(0f, 0f, 5.7f); }
        public Vector3 GetSeekerSpawn() { return new Vector3(0f, 0f, -7.8f); }
        public Vector3 GetHunterSpawn() { return new Vector3(0f, 0f, 5.7f); }
        public HiderPlan[] GetHiderPlans() { return LevelPlans; }
        public HidingSpot[] GetAlternateSpots() { return LevelAltSpots; }
    }
}
