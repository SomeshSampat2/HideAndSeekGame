using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ChromaHide
{
    /// <summary>
    /// The Toymaker's Workshop: a sunlit storybook attic of painted toys, quilts and timber beams.
    /// One open hall with four annex wings; workbenches, shelves, crates and oversized toys break
    /// it into readable zones while keeping hiding silhouettes and sight lines intact.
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
            BuildCeilingDecor();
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
                Material sm = renderer.sharedMaterial;
                if (sm == m.WallpaperToys || sm == m.CeilingPlanks || sm == m.QuiltStar || sm == m.QuiltWarm || sm == m.QuiltBlue || sm == m.QuiltGreen
                    || sm == m.WarmBulb || sm == m.FairyLight || sm == m.LanternPaper || sm == m.PuppetBackdrop || sm == m.DaySky
                    || sm == m.SignWorkshop || sm == m.SignTheatre || sm == m.SignPaint || sm == m.SignTrains || sm == m.SignPuppets || sm == m.SignPacking
                    || sm == m.BlueprintHorse || sm == m.BlueprintBear || sm == m.BlueprintTrain || sm == m.BlueprintPuppet)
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

        private void Solid(Material material, Vector3 center, Vector3 size, string tag, float uv = 1f)
        {
            Box(material, center, size, uv);
            Builder.AddColliderCentered(center.x, center.z, size.x, size.z, size.y, tag, center.y - size.y * 0.5f);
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

        private void Skylight(float cx, float cz)
        {
            WorkshopProps.SkyPanel(Builder, m.DaySky, new Vector3(cx, 4.515f, cz), 3.2f, 1.75f, true);
            Box(m.WoodBeam, new Vector3(cx, 4.48f, cz - 0.92f), new Vector3(3.45f, 0.12f, 0.12f), 1f);
            Box(m.WoodBeam, new Vector3(cx, 4.48f, cz + 0.92f), new Vector3(3.45f, 0.12f, 0.12f), 1f);
            Box(m.WoodBeam, new Vector3(cx - 1.68f, 4.48f, cz), new Vector3(0.12f, 0.12f, 1.85f), 1f);
            Box(m.WoodBeam, new Vector3(cx + 1.68f, 4.48f, cz), new Vector3(0.12f, 0.12f, 1.85f), 1f);
            Box(m.WoodBeam, new Vector3(cx, 4.47f, cz), new Vector3(0.08f, 0.08f, 1.7f), 1f);
            Box(m.WoodBeam, new Vector3(cx, 4.47f, cz), new Vector3(3.2f, 0.08f, 0.08f), 1f);
        }

        private void BuildShell()
        {
            // ---- the central hall: floor, ceiling and roof structure
            Box(m.WoodToyFloor, new Vector3(0f, -0.035f, 0f), new Vector3(24f, 0.07f, 20f), 2.2f);
            Box(m.CeilingPlanks, new Vector3(0f, 4.62f, 0f), new Vector3(24f, 0.16f, 20f), 1.8f);
            Builder.AddCollider(-12f, 12f, 4.55f, 4.8f, -10f, 10f, "ceiling");

            for (int i = 0; i < 6; i++)
            {
                float z = -8.2f + i * 3.25f;
                Box(m.WoodBeam, new Vector3(0f, 4.36f, z), new Vector3(24f, 0.24f, 0.24f), 1.2f);
            }
            foreach (float x in new[] { -10.9f, 10.9f })
            foreach (float z in new[] { -7.6f, -2.6f, 2.6f, 7.6f })
            {
                Box(m.WoodBeam, new Vector3(x, 2.2f, z), new Vector3(0.22f, 4.4f, 0.22f), 1.2f);
                Builder.AddColliderCentered(x, z, 0.28f, 0.28f, 4.2f, "post");
                // cream collars and iron straps
                Box(m.ToyCream, new Vector3(x, 1.02f, z), new Vector3(0.29f, 0.09f, 0.29f), 1f);
                Box(m.ToyCream, new Vector3(x, 3.18f, z), new Vector3(0.29f, 0.09f, 0.29f), 1f);
                Box(m.Iron, new Vector3(x, 2.0f, z), new Vector3(0.27f, 0.06f, 0.27f), 1f);
                // diagonal braces into the ceiling
                float inward = x < 0f ? 1f : -1f;
                Builder.Batch(m.WoodBeam).CylinderBetween(new Vector3(x, 3.5f, z), new Vector3(x + inward * 1.05f, 4.34f, z), 0.075f, 0.06f, 8, 1.2f, m.BaseColor(m.WoodBeam));
                Builder.Batch(m.WoodBeam).CylinderBetween(new Vector3(x, 3.5f, z), new Vector3(x + inward * 0.72f, 4.34f, z - 0.72f), 0.06f, 0.05f, 8, 1.2f, m.BaseColor(m.WoodBeam));
                Builder.Batch(m.WoodBeam).CylinderBetween(new Vector3(x, 3.5f, z), new Vector3(x + inward * 0.72f, 4.34f, z + 0.72f), 0.06f, 0.05f, 8, 1.2f, m.BaseColor(m.WoodBeam));
            }
            foreach (float x in new[] { -8f, -4f, 0f, 4f, 8f })
                Box(m.WoodBeam, new Vector3(x, 4.43f, 0f), new Vector3(0.18f, 0.18f, 19.8f), 1.2f);
            Skylight(-5.4f, -0.8f);
            Skylight(5.4f, -0.8f);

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
            Box(m.WoodToyFloor, new Vector3(cx, -0.035f, cz), new Vector3(w, 0.07f, d), 2.2f);
            Box(m.CeilingPlanks, new Vector3(cx, 4.62f, cz), new Vector3(w, 0.16f, d), 1.8f);
            Builder.AddCollider(x1, x2, 4.55f, 4.8f, z1, z2, "ceiling");
            if (w >= d)
            {
                for (float z = z1 + 1.6f; z < z2 - 0.5f; z += 3.2f) Box(m.WoodBeam, new Vector3(cx, 4.36f, z), new Vector3(w, 0.24f, 0.24f), 1.2f);
                foreach (float x in new[] { cx - 6f, cx, cx + 6f }) Box(m.WoodBeam, new Vector3(x, 4.43f, cz), new Vector3(0.18f, 0.18f, d - 0.2f), 1.2f);
            }
            else
            {
                for (float x = x1 + 1.6f; x < x2 - 0.5f; x += 3.2f) Box(m.WoodBeam, new Vector3(x, 4.36f, cz), new Vector3(0.24f, 0.24f, d), 1.2f);
                foreach (float z in new[] { cz - 6f, cz, cz + 6f }) Box(m.WoodBeam, new Vector3(cx, 4.43f, z), new Vector3(w - 0.2f, 0.18f, 0.18f), 1.2f);
            }
            Skylight(cx, cz);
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
                Solid(m.WallpaperToys, WallPos(alongX, fixedCoord, (s.x + s.y) * 0.5f, height * 0.5f), WallSize(alongX, s.y - s.x, height, thick), "wall", 2.6f);

            foreach (Vector2 g in gaps)
            {
                float len = g.y - g.x;
                float c = (g.x + g.y) * 0.5f;
                float lintel = height - DoorTop;
                Solid(m.WallpaperToys, WallPos(alongX, fixedCoord, c, DoorTop + lintel * 0.5f), WallSize(alongX, len, lintel, thick), "wall", 2.6f);
                foreach (float edge in new[] { g.x, g.y })
                    Box(m.WoodBeam, WallPos(alongX, fixedCoord, edge, DoorTop * 0.5f), WallSize(alongX, 0.16f, DoorTop, thick + 0.14f), 1.2f);
                Box(m.WoodBeam, WallPos(alongX, fixedCoord, c, DoorTop + 0.09f), WallSize(alongX, len + 0.34f, 0.18f, thick + 0.14f), 1.2f);
                Box(m.ToyCream, WallPos(alongX, fixedCoord, c, DoorTop + 0.19f), WallSize(alongX, len + 0.2f, 0.035f, thick + 0.2f), 1f);
                Box(m.Gold, WallPos(alongX, fixedCoord, c, 0.015f), WallSize(alongX, len, 0.03f, thick + 0.12f), 1f);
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
                Box(m.WainscotTeal, WallPos(alongX, fixedCoord + d * 0.165f, c, 0.72f), WallSize(alongX, len, 1.34f, 0.08f), 1.1f);
                Box(m.ToyCream, WallPos(alongX, fixedCoord + d * 0.215f, c, 1.43f), WallSize(alongX, len, 0.09f, 0.14f), 1.1f);
                Box(m.Gold, WallPos(alongX, fixedCoord + d * 0.25f, c, 1.385f), WallSize(alongX, len, 0.022f, 0.055f), 1f);
                Box(m.WoodBeam, WallPos(alongX, fixedCoord + d * 0.23f, c, 0.11f), WallSize(alongX, len, 0.22f, 0.15f), 1.1f);
                Box(m.ToyCream, WallPos(alongX, fixedCoord + d * 0.19f, c, 3.02f), WallSize(alongX, len, 0.07f, 0.1f), 1f);
                float first = Mathf.Ceil((s.x + 0.35f - 1.5f) / 3f) * 3f + 1.5f;
                for (float p = first; p < s.y - 0.35f; p += 3f)
                {
                    bool blocked = battenSkip != null && System.Array.IndexOf(battenSkip, p) >= 0;
                    foreach (Vector2 g in activeGaps)
                        if (p > g.x - 0.35f && p < g.y + 0.35f) blocked = true;
                    if (blocked) continue;
                    Box(m.WoodBeam, WallPos(alongX, fixedCoord + d * 0.18f, p, 2.76f), WallSize(alongX, 0.1f, 2.55f, 0.09f), 1.1f);
                    Box(m.ToyCream, WallPos(alongX, fixedCoord + d * 0.2f, p, 4.06f), WallSize(alongX, 0.17f, 0.07f, 0.13f), 1f);
                    Box(m.ToyCream, WallPos(alongX, fixedCoord + d * 0.2f, p, 1.49f), WallSize(alongX, 0.17f, 0.07f, 0.13f), 1f);
                }
            }
        }

        // ------------------------------------------------------------------
        // Hall dressing
        // ------------------------------------------------------------------

        private void BuildFloorDetails()
        {
            WorkshopProps.QuiltRug(Builder, m, m.QuiltWarm, -7.7f, -5.8f, 3.9f, 2.9f, 0f);
            WorkshopProps.QuiltRug(Builder, m, m.QuiltStar, 7.8f, -5.7f, 3.9f, 2.7f, 0f);
            WorkshopProps.QuiltRug(Builder, m, m.QuiltGreen, 0f, 5.3f, 6.0f, 3.5f, 0f);
            WorkshopProps.QuiltRug(Builder, m, m.QuiltBlue, -5.2f, 3.05f, 2.7f, 1.65f, 0f);
            WorkshopProps.QuiltRug(Builder, m, m.QuiltWarm, 5.25f, 3.05f, 2.7f, 1.65f, 0f);
            WorkshopProps.QuiltRug(Builder, m, m.QuiltBlue, 0f, -1.1f, 3.5f, 3.0f, 0f);

            // paint-splattered cutting paper around the central benches
            Box(m.WoodPlywood, new Vector3(0f, 0.009f, -0.35f), new Vector3(7.9f, 0.014f, 6.1f), 0.7f);
            Box(m.Paper, new Vector3(0f, 0.018f, -0.35f), new Vector3(7.5f, 0.018f, 5.7f), 0.7f);
            Material[] paint = { m.ToyRed, m.ToyMustard, m.ToyTeal, m.ToyCobalt, m.ToyPlum, m.ToyOrange };
            Rng rng = new Rng(1729);
            for (int i = 0; i < 34; i++)
            {
                float x = rng.Range(-3.3f, 3.3f);
                float z = rng.Range(-3.0f, 2.4f);
                float r = rng.Range(0.02f, 0.06f);
                Builder.Batch(paint[i % paint.Length]).Cylinder(new Vector3(x, 0.03f, z), r, r * 0.85f, 0.008f, 10, 1f, m.BaseColor(paint[i % paint.Length]));
            }
            WorkshopProps.PaintSplat(Builder, m, -2.7f, 1.4f, 1.4f, 22f);
            WorkshopProps.PaintSplat(Builder, m, 2.9f, -2.6f, 1.3f, 140f);
            WorkshopProps.PaintSplat(Builder, m, 1.2f, 2.2f, 1.1f, 260f);
            WorkshopProps.PaintSplat(Builder, m, -3.2f, -2.9f, 1.2f, 80f);
        }

        private void BuildWorkbenches()
        {
            WorkshopProps.Workbench(Builder, m, -4.25f, -0.35f, 3.35f, 1.65f, 0, true);
            WorkshopProps.Workbench(Builder, m, 4.25f, -0.35f, 3.35f, 1.65f, 1, true);
            WorkshopProps.Workbench(Builder, m, 0f, -5.15f, 4.9f, 1.45f, 2, true);
            WorkshopProps.Workbench(Builder, m, 7.8f, 8.05f, 2.7f, 1.25f, 3, false);
            WorkshopProps.Workbench(Builder, m, -8.0f, 8.05f, 2.5f, 1.2f, 4, false);

            WorkshopProps.Pegboard(Builder, m, -8.25f, 2.45f, 9.88f, 2.5f, 1.3f, Vector3.back);
            WorkshopProps.Pegboard(Builder, m, 8.25f, 2.45f, 9.88f, 2.5f, 1.3f, Vector3.back);
        }

        private void BuildStorage()
        {
            WorkshopProps.ToyShelf(Builder, m, -11.62f, -4.8f, 90f, 3.4f, 2.7f, 0, 101u);
            WorkshopProps.ToyShelf(Builder, m, -11.62f, 4.0f, 90f, 3.5f, 2.7f, 1, 102u);
            WorkshopProps.ToyShelf(Builder, m, 11.62f, -3.8f, -90f, 3.6f, 2.7f, 2, 103u);
            WorkshopProps.ToyShelf(Builder, m, 11.62f, 4.2f, -90f, 3.3f, 2.7f, 3, 104u);
            WorkshopProps.CrateStack(Builder, m, -11.0f, -8.5f, 0.95f, 201u);
            WorkshopProps.CrateStack(Builder, m, 10.0f, 5.35f, 1.05f, 202u);
            WorkshopProps.CrateStack(Builder, m, -10.0f, 5.35f, 0.9f, 203u);
        }

        private void BuildToyZones()
        {
            BlockCastle(-6.6f, -2.1f, 0, 310u);
            WorkshopProps.TeddyBear(Builder, m, -9.2f, -6.3f, 1.1f, 48f, 0);
            WorkshopProps.DollHouse(Builder, m, -8.9f, -8.4f, 0f, 1);
            WorkshopProps.TrainSet(Builder, m, 7.7f, -5.9f, 301u, 0);
            WorkshopProps.TrainConsist(Builder, m, 7.9f, -7.15f, 0f, 0.72f);
            Builder.AddColliderCentered(7.9f, -7.15f, 2.95f, 0.62f, 0.72f, "toy train");
            PlaceToyModel("vehicle-racer", new Vector3(7.1f, 0.035f, -5.2f), 104f, 1.0f, true);
            PlaceToyModel("vehicle-speedster", new Vector3(-5.0f, 0.97f, 0.05f), -68f, 0.54f);
            PlaceToyModel("vehicle-truck", new Vector3(8.4f, 0.965f, 8.2f), -90f, 0.43f);
            WorkshopProps.RockingHorse(Builder, m, 8.9f, -0.2f, 180f);
            WorkshopProps.WrappingStation(Builder, m, -5.2f, 6.9f, 0f);
            WorkshopProps.ToyDrum(Builder, m, -2.9f, -6.8f, 1.0f);
            WorkshopProps.SpoolCluster(Builder, m, 2.9f, -6.8f);
            WorkshopProps.JackInTheBox(Builder, m, -3.7f, 4.1f, 1.0f, 14f);
            WorkshopProps.Xylophone(Builder, m, -3.7f, 0.96f, 0.1f);
            WorkshopProps.BuildDoll(Builder, m, new Vector3(-3.35f, 0.96f, 0.32f), 0.72f, 18f, m.ToyRose, m.BookBrown);
            WorkshopProps.BuildDoll(Builder, m, new Vector3(3.35f, 0.96f, 0.28f), 0.72f, -14f, m.ToyTeal, m.ToyMustard);
            WorkshopProps.BuildDoll(Builder, m, new Vector3(7.4f, 0.96f, 8.0f), 0.64f, 12f, m.ToyPlum, m.BookBrown);
            WorkshopProps.BuildDoll(Builder, m, new Vector3(-8.15f, 0.96f, 8.0f), 0.64f, -18f, m.ToyMustard, m.BookOchre);
            ScatteredBlocks();
            ScatteredCraftClutter();
            BuildGiftPile(4.7f, 6.65f, 204u);
            WorkshopProps.Nutcracker(Builder, m, 10.2f, 7.8f, 232f);
        }

        private void BuildGiftPile(float x, float z, uint seed)
        {
            Rng rng = new Rng(seed);
            Material[] wraps = { m.GiftWrapStripes, m.GiftWrapDots, m.GiftWrapStars };
            Material[] ribbons = { m.ToyMustard, m.ToyRed, m.ToyTeal, m.ToyCream };
            for (int i = 0; i < 5; i++)
            {
                float a = i / 5f * MathX.Tau + 0.4f;
                float r = i == 0 ? 0f : 0.34f;
                float w = rng.Range(0.26f, 0.4f);
                float h = rng.Range(0.2f, 0.36f);
                float d = rng.Range(0.24f, 0.34f);
                Vector3 pos = new Vector3(x + Mathf.Cos(a) * r, i == 4 ? 0.26f : 0.02f, z + Mathf.Sin(a) * r * 0.75f);
                WorkshopProps.WrappedGift(Builder, m, pos, w, h, d, rng.Range(-28f, 28f), wraps[i % wraps.Length], ribbons[i % ribbons.Length]);
            }
            Builder.AddColliderCentered(x, z, 1.15f, 0.9f, 0.55f, "gifts");
        }

        private void BuildWallDetails()
        {
            // hall north wall: three sunny windows
            WorkshopProps.WorkshopWindow(Builder, m, -5.8f, 2.65f, 9.9f, 1.5f, 1.32f, Vector3.back, m.GinghamRed, 0);
            WorkshopProps.WorkshopWindow(Builder, m, 0f, 2.65f, 9.9f, 1.5f, 1.32f, Vector3.back, m.GinghamTeal, 1);
            WorkshopProps.WorkshopWindow(Builder, m, 5.8f, 2.65f, 9.9f, 1.5f, 1.32f, Vector3.back, m.GinghamRed, 2);

            // hall south wall: blueprint sheets, the big workshop sign and the cuckoo clock
            WorkshopProps.BlueprintFrame(Builder, m, m.BlueprintHorse, -7.2f, 2.45f, -9.93f, 1.1f, 0.85f, Vector3.forward);
            WorkshopProps.BlueprintFrame(Builder, m, m.BlueprintBear, -2.4f, 2.45f, -9.93f, 1.1f, 0.85f, Vector3.forward);
            WorkshopProps.BlueprintFrame(Builder, m, m.BlueprintTrain, 2.4f, 2.45f, -9.93f, 1.1f, 0.85f, Vector3.forward);
            WorkshopProps.BlueprintFrame(Builder, m, m.BlueprintPuppet, 7.2f, 2.45f, -9.93f, 1.1f, 0.85f, Vector3.forward);
            WorkshopProps.CuckooClock(Builder, m, -5.9f, 3.3f, -9.88f, 0f);
            WorkshopProps.SignPanel(Builder, m, m.SignWorkshop, 0f, 3.78f, -9.92f, 3.3f, 0.78f, Vector3.forward);

            // signs over the doorways
            WorkshopProps.SignPanel(Builder, m, m.SignPacking, 0f, 3.82f, 9.9f, 2.0f, 0.5f, Vector3.back);
            WorkshopProps.SignPanel(Builder, m, m.SignPaint, -11.9f, 3.8f, -0.3f, 2.0f, 0.5f, Vector3.right);
            WorkshopProps.SignPanel(Builder, m, m.SignTrains, 11.9f, 3.8f, 0.3f, 2.0f, 0.5f, Vector3.left);
            WorkshopProps.SignPanel(Builder, m, m.SignPuppets, 0f, 3.82f, -10.26f, 2.0f, 0.5f, Vector3.back);

            WorkshopProps.BuntingLine(Builder, m, new Vector3(-11.6f, 3.88f, -8.6f), new Vector3(11.6f, 3.88f, -8.6f), 0.55f, 26);
            WorkshopProps.BuntingLine(Builder, m, new Vector3(-11.6f, 3.8f, 6.3f), new Vector3(11.6f, 3.8f, 6.3f), 0.5f, 26);
        }

        private void BuildCeilingDecor()
        {
            Builder.Chunk = "hall";
            // fairy lights across the hall
            WorkshopProps.FairyLights(Builder, m, new Vector3(-11.7f, 4.06f, -6.5f), new Vector3(11.7f, 4.06f, -6.5f), 0.55f, 0.72f);
            WorkshopProps.FairyLights(Builder, m, new Vector3(-11.7f, 4.06f, 0.2f), new Vector3(11.7f, 4.06f, 0.2f), 0.55f, 0.72f);
            WorkshopProps.FairyLights(Builder, m, new Vector3(-11.7f, 4.06f, 5.6f), new Vector3(11.7f, 4.06f, 5.6f), 0.5f, 0.72f);

            // hanging toys
            WorkshopProps.HangingBiplane(Builder, m, -3.8f, 3.32f, -4.2f, 28f, -10f);
            WorkshopProps.HangingBiplane(Builder, m, 3.9f, 3.42f, -5.3f, -24f, 8f);
            WorkshopProps.Kite(Builder, m, 6.3f, 3.55f, -1.5f, -18f, 0);
            WorkshopProps.Kite(Builder, m, -6.6f, 3.5f, 0.5f, 22f, 1);

            // paper lanterns
            WorkshopProps.PaperLantern(Builder, m, -9.4f, 3.4f, -1.2f, 0.22f);
            WorkshopProps.PaperLantern(Builder, m, 9.4f, 3.4f, 1.4f, 0.2f);
            WorkshopProps.PaperLantern(Builder, m, -9.4f, 3.4f, 7.0f, 0.2f);
            WorkshopProps.PaperLantern(Builder, m, 9.4f, 3.4f, -7.4f, 0.22f);
        }

        private void BuildWings()
        {
            Color warm = new Color(1f, 0.76f, 0.52f);

            // ================= WEST: the paint and glue room =================
            Builder.Chunk = "west";
            WorkshopProps.Workbench(Builder, m, -18f, -6.2f, 4.4f, 1.5f, 5, true);
            WorkshopProps.Workbench(Builder, m, -18f, 6.4f, 4.4f, 1.5f, 6, false);
            WorkshopProps.Workbench(Builder, m, -21.5f, 0.2f, 2.4f, 1.3f, 7, false);
            WorkshopProps.ToyShelf(Builder, m, -23.62f, -5.5f, 90f, 3.4f, 2.7f, 4, 111u);
            WorkshopProps.ToyShelf(Builder, m, -23.62f, 5.5f, 90f, 3.4f, 2.7f, 5, 112u);
            WorkshopProps.CrateStack(Builder, m, -22.8f, -9f, 1.2f, 211u);
            WorkshopProps.CrateStack(Builder, m, -22.6f, 9f, 1f, 212u);
            WorkshopProps.CrateStack(Builder, m, -13f, -9f, 0.9f, 213u);
            WorkshopProps.TeddyBear(Builder, m, -16f, 0.5f, 1.3f, 35f, 1);
            WorkshopProps.DollHouse(Builder, m, -16.5f, -8.2f, 0f, 2);
            WorkshopProps.QuiltRug(Builder, m, m.QuiltStar, -18f, 0.2f, 5.4f, 3.6f, 0f);
            WorkshopProps.PaintBuckets(Builder, m, -14f, 8.4f, 221u);
            WorkshopProps.PaintBuckets(Builder, m, -21f, -8.6f, 222u);
            WorkshopProps.PaintSplat(Builder, m, -15.6f, 4.4f, 1.8f, 40f);
            WorkshopProps.PaintSplat(Builder, m, -20.6f, -4.6f, 1.5f, 200f);
            WorkshopProps.Pegboard(Builder, m, -18f, 2.45f, 9.88f, 3.3f, 1.3f, Vector3.back);
            WorkshopProps.WallShelf(Builder, m, -18f, 3.35f, 9.87f, 1.6f, Vector3.back, 0);
            WorkshopProps.Easel(Builder, m, -22.8f, 3.2f, 90f);
            WorkshopProps.BuildDoll(Builder, m, new Vector3(-19.5f, 0.96f, -6.2f), 0.74f, 18f, m.ToyRose, m.BookBrown);
            WorkshopProps.BuildDoll(Builder, m, new Vector3(-16.4f, 0.96f, 6.4f), 0.72f, -15f, m.ToyTeal, m.ToyMustard);
            WorkshopProps.BlueprintFrame(Builder, m, m.BlueprintPuppet, -21.0f, 2.5f, -9.92f, 1.1f, 0.85f, Vector3.forward);
            WorkshopProps.WallShelf(Builder, m, -15.9f, 3.15f, -9.87f, 1.5f, Vector3.forward, 0);
            WorkshopProps.BlueprintFrame(Builder, m, m.BlueprintBear, -12.25f, 2.5f, -5.0f, 1.1f, 0.85f, Vector3.left);
            WorkshopProps.WallShelf(Builder, m, -12.29f, 3.15f, 5.6f, 1.6f, Vector3.left, 2);
            WorkshopProps.WorkshopWindow(Builder, m, -23.94f, 2.65f, 0.2f, 1.5f, 1.3f, Vector3.right, m.GinghamTeal, 3);
            WorkshopProps.PendantLamp(Builder, m, -18f, -3f, m.ToyRed);
            WorkshopProps.PendantLamp(Builder, m, -18f, 3.5f, m.ToyMustard);
            WorkshopProps.PendantLamp(Builder, m, -21.5f, -7.5f, m.ToyTeal);
            AddPoint(new Vector3(-18f, 2.65f, -3f), 2.4f, 10f, warm);
            AddPoint(new Vector3(-18f, 2.65f, 3.5f), 2.4f, 10f, warm);
            AddPoint(new Vector3(-21.5f, 2.65f, -7.5f), 2.2f, 9f, warm);
            WorkshopProps.BuntingLine(Builder, m, new Vector3(-23.6f, 3.82f, -2.8f), new Vector3(-12.4f, 3.82f, -2.8f), 0.45f, 18);
            WorkshopProps.FairyLights(Builder, m, new Vector3(-23.5f, 4.05f, 2.2f), new Vector3(-12.5f, 4.05f, 2.2f), 0.45f, 0.72f);
            WorkshopProps.Kite(Builder, m, -19.5f, 3.5f, -7.6f, 18f, 0);
            WorkshopProps.PaperLantern(Builder, m, -14.6f, 3.5f, -8.0f, 0.22f);
            WorkshopProps.PaperLantern(Builder, m, -21.4f, 3.5f, 8.0f, 0.2f);

            // ================= EAST: the train hall =================
            Builder.Chunk = "east";
            WorkshopProps.TrainSet(Builder, m, 18.2f, -5f, 302u, 1);
            WorkshopProps.TrainConsist(Builder, m, 18.5f, -6.25f, 0f, 0.72f);
            Builder.AddColliderCentered(18.5f, -6.25f, 2.9f, 0.62f, 0.72f, "toy train");
            WorkshopProps.TrainSet(Builder, m, 18.8f, 5f, 303u, 2);
            WorkshopProps.TrainConsist(Builder, m, 18.8f, 3.75f, 180f, 0.68f);
            Builder.AddColliderCentered(18.8f, 3.75f, 2.8f, 0.6f, 0.68f, "toy train");
            WorkshopProps.ToyShelf(Builder, m, 23.62f, -4.5f, -90f, 3.6f, 2.7f, 6, 113u);
            WorkshopProps.ToyShelf(Builder, m, 23.62f, 4.5f, -90f, 3.6f, 2.7f, 7, 114u);
            WorkshopProps.Workbench(Builder, m, 19f, 8.4f, 3.6f, 1.2f, 8, false);
            WorkshopProps.RockingHorse(Builder, m, 14.8f, -8f, 180f);
            WorkshopProps.ToyDrum(Builder, m, 21f, -7.6f, 1f);
            BlockCastle(14.6f, 3.9f, 1, 311u);
            WorkshopProps.CrateStack(Builder, m, 22.8f, -8.8f, 1.1f, 231u);
            WorkshopProps.CrateStack(Builder, m, 22.9f, 9f, 1f, 232u);
            WorkshopProps.SpoolCluster(Builder, m, 15f, 8.6f);
            WorkshopProps.JackInTheBox(Builder, m, 21.6f, -2.9f, 1f, -25f);
            WorkshopProps.QuiltRug(Builder, m, m.QuiltGreen, 20.8f, 0.3f, 3.2f, 2.6f, 0f);
            PlaceToyModel("vehicle-racer", new Vector3(14.0f, 0.035f, -0.9f), 20f, 1f, true);
            PlaceToyModel("vehicle-truck", new Vector3(15.2f, 0.035f, -3.2f), -70f, 1f, true);
            WorkshopProps.WorkshopWindow(Builder, m, 23.94f, 2.65f, 0.2f, 1.5f, 1.3f, Vector3.left, m.GinghamRed, 4);
            WorkshopProps.BlueprintFrame(Builder, m, m.BlueprintTrain, 20.2f, 2.5f, -9.92f, 1.1f, 0.85f, Vector3.forward);
            WorkshopProps.WallShelf(Builder, m, 16.2f, 3.15f, -9.87f, 1.5f, Vector3.forward, 1);
            WorkshopProps.BlueprintFrame(Builder, m, m.BlueprintHorse, 12.25f, 2.5f, -4.6f, 1.1f, 0.85f, Vector3.right);
            WorkshopProps.WallShelf(Builder, m, 12.29f, 3.15f, 5.4f, 1.6f, Vector3.right, 0);
            WorkshopProps.WallShelf(Builder, m, 19f, 3.35f, 9.87f, 1.7f, Vector3.back, 1);
            WorkshopProps.PendantLamp(Builder, m, 18f, -1.5f, m.ToyCobalt);
            WorkshopProps.PendantLamp(Builder, m, 18f, 6f, m.ToyMustard);
            AddPoint(new Vector3(18f, 2.65f, -1.5f), 2.4f, 10f, warm);
            AddPoint(new Vector3(18f, 2.65f, 6f), 2.2f, 9f, warm);
            AddPoint(new Vector3(18.5f, 2.3f, -6.2f), 2.0f, 7f, warm);
            WorkshopProps.BuntingLine(Builder, m, new Vector3(12.4f, 3.82f, -2.4f), new Vector3(23.6f, 3.82f, -2.4f), 0.4f, 18);
            WorkshopProps.FairyLights(Builder, m, new Vector3(12.5f, 4.05f, 2.6f), new Vector3(23.5f, 4.05f, 2.6f), 0.45f, 0.72f);
            WorkshopProps.HangingBiplane(Builder, m, 18.5f, 3.45f, 0.8f, 25f, -8f);
            WorkshopProps.PaperLantern(Builder, m, 21.4f, 3.5f, -8.0f, 0.22f);
            WorkshopProps.PaperLantern(Builder, m, 14.6f, 3.5f, 8.2f, 0.2f);

            // ================= SOUTH: the puppet atelier =================
            Builder.Chunk = "south";
            WorkshopProps.PuppetStage(Builder, m, 0f, -19.5f);
            WorkshopProps.DollHouse(Builder, m, -8f, -11.2f, 180f, 0);
            WorkshopProps.DollHouse(Builder, m, 8f, -11.2f, 180f, 2);
            WorkshopProps.ToyShelf(Builder, m, -11.62f, -16f, 90f, 3.6f, 2.7f, 8, 115u);
            WorkshopProps.ToyShelf(Builder, m, 11.62f, -16f, -90f, 3.6f, 2.7f, 9, 116u);
            WorkshopProps.Workbench(Builder, m, -6.2f, -12.8f, 3.4f, 1.3f, 9, false);
            WorkshopProps.Workbench(Builder, m, 6.2f, -12.8f, 3.4f, 1.3f, 10, false);
            WorkshopProps.TeddyBear(Builder, m, -9.2f, -14.8f, 1f, 60f, 2);
            WorkshopProps.TeddyBear(Builder, m, 9.2f, -18.2f, 1.2f, -55f, 1);
            WorkshopProps.BuildDoll(Builder, m, new Vector3(-6.2f, 0.96f, -12.8f), 0.74f, 10f, m.ToyRose, m.BookBrown);
            WorkshopProps.BuildDoll(Builder, m, new Vector3(6.2f, 0.96f, -12.8f), 0.74f, -10f, m.ToyTeal, m.ToyMustard);
            WorkshopProps.CrateStack(Builder, m, -10.2f, -21f, 1f, 241u);
            WorkshopProps.CrateStack(Builder, m, 10.2f, -21f, 1.1f, 242u);
            WorkshopProps.TheatreBench(Builder, m, -3f, -15.4f, 180f, m.VelvetRed);
            WorkshopProps.TheatreBench(Builder, m, 3f, -15.4f, 180f, m.VelvetRed);
            WorkshopProps.TheatreBench(Builder, m, -3f, -16.8f, 180f, m.VelvetGreen);
            WorkshopProps.TheatreBench(Builder, m, 3f, -16.8f, 180f, m.VelvetGreen);
            WorkshopProps.QuiltRug(Builder, m, m.QuiltWarm, 0f, -15.8f, 6.4f, 2.8f, 0f);
            WorkshopProps.WorkshopWindow(Builder, m, -7.4f, 2.65f, -21.94f, 1.5f, 1.3f, Vector3.forward, m.GinghamTeal, 5);
            WorkshopProps.WorkshopWindow(Builder, m, 7.4f, 2.65f, -21.94f, 1.5f, 1.3f, Vector3.forward, m.GinghamRed, 6);
            WorkshopProps.WallShelf(Builder, m, -6.5f, 3.15f, -10.29f, 1.5f, Vector3.back, 0);
            WorkshopProps.WallShelf(Builder, m, 6.5f, 3.15f, -10.29f, 1.5f, Vector3.back, 1);
            WorkshopProps.PendantLamp(Builder, m, -4f, -16f, m.ToyTeal);
            WorkshopProps.PendantLamp(Builder, m, 4f, -16f, m.ToyCobalt);
            AddPoint(new Vector3(-4f, 2.65f, -16f), 2.4f, 10f, warm);
            AddPoint(new Vector3(4f, 2.65f, -16f), 2.4f, 10f, warm);
            AddPoint(new Vector3(0f, 3.0f, -17.6f), 2.8f, 10f, new Color(1f, 0.7f, 0.46f));
            AddStageSpot(new Vector3(0f, 4.15f, -13.4f), new Vector3(0f, 1.5f, -18.8f), 16f, 13f, 55f, 28f, new Color(1f, 0.84f, 0.58f), true);
            WorkshopProps.BuntingLine(Builder, m, new Vector3(-11.6f, 3.85f, -12.8f), new Vector3(11.6f, 3.85f, -12.8f), 0.5f, 26);
            WorkshopProps.FairyLights(Builder, m, new Vector3(-11.6f, 4.05f, -13.8f), new Vector3(11.6f, 4.05f, -13.8f), 0.45f, 0.72f);
            WorkshopProps.HangingBiplane(Builder, m, 0f, 3.45f, -14.1f, 12f, -6f);
            WorkshopProps.PaperLantern(Builder, m, -7.6f, 3.5f, -20.6f, 0.22f);
            WorkshopProps.PaperLantern(Builder, m, 7.6f, 3.5f, -20.6f, 0.22f);

            // ================= NORTH: the packing warehouse =================
            Builder.Chunk = "north";
            int shelfVariant = 10;
            uint shelfSeed = 120u;
            foreach (float z in new[] { 14f, 18f })
            {
                foreach (float x in new[] { -8.8f, -5f })
                    WorkshopProps.ToyShelf(Builder, m, x, z, 90f, 3.6f, 2.7f, shelfVariant++, shelfSeed++);
                foreach (float x in new[] { 5f, 8.8f })
                    WorkshopProps.ToyShelf(Builder, m, x, z, -90f, 3.6f, 2.7f, shelfVariant++, shelfSeed++);
            }
            WorkshopProps.ToyShelf(Builder, m, -11.62f, 13f, 90f, 3.4f, 2.7f, 18, 128u);
            WorkshopProps.ToyShelf(Builder, m, -11.62f, 19.5f, 90f, 3.4f, 2.7f, 19, 129u);
            WorkshopProps.ToyShelf(Builder, m, 11.62f, 13f, -90f, 3.4f, 2.7f, 20, 130u);
            WorkshopProps.ToyShelf(Builder, m, 11.62f, 19.5f, -90f, 3.4f, 2.7f, 21, 131u);
            WorkshopProps.WrappingStation(Builder, m, -6.5f, 11.6f, 0f);
            WorkshopProps.WrappingStation(Builder, m, 6.5f, 11.6f, 0f);
            WorkshopProps.CrateStack(Builder, m, -9f, 20.9f, 1.1f, 251u);
            WorkshopProps.CrateStack(Builder, m, -6.5f, 20.9f, 1f, 252u);
            WorkshopProps.CrateStack(Builder, m, 6.5f, 20.9f, 1.1f, 253u);
            WorkshopProps.CrateStack(Builder, m, 9.2f, 20.8f, 1.2f, 254u);
            WorkshopProps.CrateStack(Builder, m, 0f, 20.8f, 1.3f, 255u);
            WorkshopProps.Barrel(Builder, m, -11.1f, 10.75f, 1f);
            WorkshopProps.Barrel(Builder, m, 11.1f, 10.75f, 1f);
            BuildGiftPile(0f, 12.4f, 205u);
            WorkshopProps.Carousel(Builder, m, 0f, 16f);
            WorkshopProps.WorkshopWindow(Builder, m, -3.5f, 2.65f, 21.94f, 1.5f, 1.3f, Vector3.back, m.GinghamTeal, 7);
            WorkshopProps.WorkshopWindow(Builder, m, 3.5f, 2.65f, 21.94f, 1.5f, 1.3f, Vector3.back, m.GinghamRed, 8);
            WorkshopProps.WallShelf(Builder, m, -11.87f, 3.1f, 16.2f, 1.4f, Vector3.right, 0);
            WorkshopProps.WallShelf(Builder, m, 11.87f, 3.1f, 16.2f, 1.4f, Vector3.left, 1);
            WorkshopProps.PendantLamp(Builder, m, -6.5f, 16f, m.ToyRed);
            WorkshopProps.PendantLamp(Builder, m, 6.5f, 16f, m.ToyMustard);
            WorkshopProps.PendantLamp(Builder, m, -2.6f, 13.0f, m.ToyCobalt);
            AddPoint(new Vector3(-6.5f, 2.65f, 16f), 2.6f, 10f, warm);
            AddPoint(new Vector3(6.5f, 2.65f, 16f), 2.6f, 10f, warm);
            AddPoint(new Vector3(0f, 2.7f, 19.8f), 2.4f, 10f, new Color(1f, 0.72f, 0.46f));
            AddPoint(new Vector3(0f, 2.55f, 16f), 2.0f, 6.5f, new Color(1f, 0.78f, 0.5f));
            AddPoint(new Vector3(-2.6f, 2.65f, 13.0f), 2.0f, 8f, warm);
            WorkshopProps.BuntingLine(Builder, m, new Vector3(-11.6f, 3.85f, 12.5f), new Vector3(11.6f, 3.85f, 12.5f), 0.5f, 26);
            WorkshopProps.FairyLights(Builder, m, new Vector3(-11.6f, 4.05f, 14.4f), new Vector3(11.6f, 4.05f, 14.4f), 0.45f, 0.72f);
            WorkshopProps.HangingBiplane(Builder, m, 5.2f, 3.4f, 16.0f, 150f, -8f);
            WorkshopProps.Kite(Builder, m, -6.8f, 3.55f, 16.4f, 22f, 1);
            WorkshopProps.PaperLantern(Builder, m, -7.5f, 3.5f, 20.6f, 0.22f);
            WorkshopProps.PaperLantern(Builder, m, 7.5f, 3.5f, 20.6f, 0.22f);

            Builder.Chunk = "hall";
        }

        private void BlockCastle(float x, float z, int variant, uint seed)
        {
            Material[] mats = { m.ToyRed, m.ToyCobalt, m.ToyMustard, m.ToyTeal, m.ToyPlum };
            string[] pieces =
            {
                "square-hq-brick-2x2", "bevel-hq-brick-2x4", "square-hq-brick-2x2", "square-hq-brick-1x2"
            };
            // wooden play tray with a green felt mat and a little road
            Builder.Batch(m.WoodPlywood).RoundedBox(new Vector3(x, 0.018f, z + 0.15f), new Vector3(3.68f, 0.036f, 1.98f),
                new Vector3(0.02f, 0.0126f, 0.02f), 1.1f, m.BaseColor(m.WoodPlywood), 1);
            Box(m.ToySage, new Vector3(x, 0.043f, z + 0.15f), new Vector3(3.4f, 0.02f, 1.7f), 1f);
            Box(m.ToyCream, new Vector3(x, 0.056f, z - 0.22f), new Vector3(0.4f, 0.012f, 0.48f), 1f);
            Box(m.ToyCream, new Vector3(x + 0.08f, 0.056f, z - 0.6f), new Vector3(0.4f, 0.012f, 0.36f), 1f);
            float brickH = 0.114f * 2.35f;
            for (int row = 0; row < 3; row++)
            {
                int count = 4 - row;
                for (int col = 0; col < count; col++)
                {
                    float px = x + (col - (count - 1) * 0.5f) * 0.43f;
                    float pz = z + (col % 2 == 0 ? -0.1f : 0.1f);
                    string piece = row == 2 ? "square-hq-brick-slope-2x2" : pieces[(row + col + variant) % pieces.Length];
                    PlaceBrickModel(piece, new Vector3(px, row * brickH * 0.88f, pz), (col - row) * 7f, 2.35f, mats[(row + col + variant) % mats.Length]);
                }
            }
            // two taller turrets with flags
            foreach (float side in new[] { -1f, 1f })
            {
                float tx = x + side * 1.32f;
                for (int level = 0; level < 4; level++)
                {
                    Material mat = mats[(level + (side < 0f ? 1 : 3) + variant) % mats.Length];
                    PlaceBrickModel(level == 3 ? "square-hq-brick-slope-2x2" : "square-hq-brick-2x2",
                        new Vector3(tx, level * brickH * 0.88f, z + 0.48f), level * 90f, 2.35f, mat);
                }
                float topY = 3.1f * brickH * 0.88f + 0.25f;
                Builder.Batch(m.WoodPlywood).Cylinder(new Vector3(tx, topY + 0.26f, z + 0.48f), 0.018f, 0.022f, 0.52f, 6, 1f, m.BaseColor(m.WoodPlywood));
                Material flag = side < 0f ? m.ToyRed : m.ToyMustard;
                Vector3 p0 = new Vector3(tx, topY + 0.5f, z + 0.48f);
                Vector3 p1 = new Vector3(tx + 0.38f, topY + 0.39f, z + 0.48f);
                Vector3 p2 = new Vector3(tx, topY + 0.28f, z + 0.48f);
                WorkshopProps.ToyKnight(Builder, m, x + side * 1.5f, z - 0.52f, side * 15f + 180f, 0.62f, side < 0f ? m.ToyCobalt : m.ToyRed);
                Builder.Batch(flag).AddVertex(p0, Vector3.forward, Vector2.zero, m.BaseColor(flag));
                Builder.Batch(flag).AddVertex(p2, Vector3.forward, Vector2.right, m.BaseColor(flag));
                Builder.Batch(flag).AddVertex(p1, Vector3.forward, new Vector2(0.5f, 1f), m.BaseColor(flag));
                int bi = Builder.Batch(flag).VertexCount;
                Builder.Batch(flag).AddTriangle(bi - 3, bi - 2, bi - 1);
                Builder.Batch(flag).AddVertex(p0, Vector3.back, Vector2.zero, m.BaseColor(flag));
                Builder.Batch(flag).AddVertex(p1, Vector3.back, Vector2.right, m.BaseColor(flag));
                Builder.Batch(flag).AddVertex(p2, Vector3.back, new Vector2(0.5f, 1f), m.BaseColor(flag));
                int bi2 = Builder.Batch(flag).VertexCount;
                Builder.Batch(flag).AddTriangle(bi2 - 3, bi2 - 2, bi2 - 1);
            }
            Builder.AddColliderCentered(x, z + 0.15f, 3.2f, 1.35f, 1.25f, "toy blocks");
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

        private void ScatteredBlocks()
        {
            Material[] mats = { m.ToyRed, m.ToyMustard, m.ToyTeal, m.ToyCobalt, m.ToyPlum, m.BookGold };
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
                PlaceBrickModel(pieces[i % pieces.Length], new Vector3(spots[i].x, 0.055f, spots[i].y),
                    rng.Range(0f, 180f), scale, mats[i % mats.Length]);
            }
            for (int i = 0; i < 18; i++)
            {
                float x = rng.Range(-10.2f, 10.2f);
                float z = rng.Range(-8.2f, 8.2f);
                if (Mathf.Abs(x) < 1.0f && z > -7f && z < 7.8f) x += x < 0f ? -1.4f : 1.4f;
                float scale = rng.Range(1.35f, 2.05f);
                PlaceBrickModel(pieces[(i + 2) % pieces.Length], new Vector3(x, 0.055f, z),
                    rng.Range(0f, 180f), scale, mats[(i + 3) % mats.Length]);
            }
        }

        private void ScatteredCraftClutter()
        {
            Material[] bright = { m.ToyRed, m.ToyMustard, m.ToyTeal, m.ToyCobalt, m.ToyPlum, m.BookGold };
            Rng rng = new Rng(9241u);
            for (int i = 0; i < 150; i++)
            {
                float x = rng.Range(-10.6f, 10.6f);
                float z = rng.Range(-8.6f, 8.6f);
                if (Mathf.Abs(x) < 4.2f && z > -3.4f && z < 1.6f && i % 3 != 0) continue;
                if (Mathf.Abs(x) < 1.0f && z > -7.5f && z < 7.8f) continue;
                int kind = i % 4;
                float yaw = rng.Range(0f, 180f);
                if (kind == 0)
                {
                    Material mat = rng.Next() < 0.55f ? m.Paper : bright[i % bright.Length];
                    Vector3 pos = new Vector3(x, 0.05f, z);
                    Vector3 size = new Vector3(rng.Range(0.13f, 0.34f), 0.006f, rng.Range(0.08f, 0.24f));
                    Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
                    Builder.Batch(mat).Box(pos, size, rot, 1f, m.BaseColor(mat));
                }
                else if (kind == 1)
                {
                    Material mat = bright[i % bright.Length];
                    Vector3 a = new Vector3(x, 0.06f, z);
                    Vector3 dir = new Vector3(Mathf.Cos(yaw * Mathf.Deg2Rad), 0f, Mathf.Sin(yaw * Mathf.Deg2Rad));
                    Builder.Batch(mat).CylinderBetween(a - dir * 0.11f, a + dir * 0.11f, 0.017f, 0.017f, 8, 1f, m.BaseColor(mat), false);
                    Builder.Batch(m.WoodPlywood).CylinderBetween(a + dir * 0.11f, a + dir * 0.16f, 0.017f, 0.004f, 8, 1f, m.BaseColor(m.WoodPlywood), false);
                }
                else if (kind == 2)
                {
                    Material mat = bright[i % bright.Length];
                    float r = rng.Range(0.035f, 0.06f);
                    Builder.Batch(mat).Cylinder(new Vector3(x, 0.055f, z), r, r, 0.018f, 12, 1f, m.BaseColor(mat));
                    Builder.Batch(m.BlackFabric).Cylinder(new Vector3(x - r * 0.28f, 0.066f, z), r * 0.09f, r * 0.09f, 0.004f, 6, 1f, m.BaseColor(m.BlackFabric));
                    Builder.Batch(m.BlackFabric).Cylinder(new Vector3(x + r * 0.28f, 0.066f, z), r * 0.09f, r * 0.09f, 0.004f, 6, 1f, m.BaseColor(m.BlackFabric));
                }
                else
                {
                    float r = rng.Range(0.055f, 0.085f);
                    Builder.Batch(m.WoodPlywood).Cylinder(new Vector3(x, 0.06f, z), r, r, 0.025f, 14, 1f, m.BaseColor(m.WoodPlywood));
                    Builder.Batch(m.Brass).Cylinder(new Vector3(x, 0.075f, z), r * 0.22f, r * 0.22f, 0.008f, 10, 1f, m.BaseColor(m.Brass));
                }
            }
        }

        // ------------------------------------------------------------------
        // Barrier, lights, dust, shafts
        // ------------------------------------------------------------------

        private void BuildBarrier()
        {
            barrier = new GameObject("Toy Rope Barrier");
            barrier.transform.SetParent(Root, false);
            barrier.layer = GameConfig.WorldLayer;
            MeshBuilder mb = new MeshBuilder();
            Color brass = m.BaseColor(m.Brass);
            Color gold = m.BaseColor(m.Gold);
            Material[] ropeMats = { m.ToyRed, m.ToyMustard, m.ToyTeal, m.ToyCream };

            for (int i = 0; i <= 12; i++)
            {
                float x = -11.5f + i * (23f / 12f);
                mb.Cylinder(new Vector3(x, 0.55f, 0f), 0.035f, 0.05f, 1.1f, 10, 1f, brass);
                mb.Cylinder(new Vector3(x, 0.05f, 0f), 0.1f, 0.14f, 0.1f, 12, 1f, brass);
                mb.Torus(new Vector3(x, 0.12f, 0f), 0.115f, 0.022f, 12, 5, gold);
                mb.Sphere(new Vector3(x, 1.1f, 0f), 0.055f, 10, 7, gold);
                mb.Cone(new Vector3(x, 1.22f, 0f), 0.05f, 0.16f, 8, gold);
                mb.Torus(new Vector3(x, 1.04f, 0f), 0.05f, 0.016f, 12, 5, gold);
            }

            for (int span = 0; span < 12; span++)
            {
                float x1 = -11.5f + span * (23f / 12f);
                float x2 = -11.5f + (span + 1) * (23f / 12f);
                Color rope = m.BaseColor(ropeMats[span % ropeMats.Length]);
                Vector3 prev = new Vector3(x1, 1.02f, 0f);
                for (int j = 1; j <= 10; j++)
                {
                    float t = j / 10f;
                    Vector3 p = MathX.Bezier(new Vector3(x1, 1.02f, 0f), new Vector3((x1 + x2) * 0.5f, 0.78f, 0f), new Vector3(x2, 1.02f, 0f), t);
                    mb.CylinderBetween(prev, p, 0.03f, 0.03f, 8, 1f, rope, false);
                    prev = p;
                }
                // hanging pennant
                Vector3 mid = MathX.Bezier(new Vector3(x1, 1.02f, 0f), new Vector3((x1 + x2) * 0.5f, 0.78f, 0f), new Vector3(x2, 1.02f, 0f), 0.5f);
                Color flag = m.BaseColor(ropeMats[(span + 1) % ropeMats.Length]);
                Vector3 a = mid + new Vector3(-0.14f, -0.01f, 0f);
                Vector3 b = mid + new Vector3(0.14f, -0.01f, 0f);
                Vector3 c = mid + new Vector3(0f, -0.3f, 0f);
                mb.AddVertex(a, Vector3.forward, Vector2.zero, flag);
                mb.AddVertex(b, Vector3.forward, Vector2.right, flag);
                mb.AddVertex(c, Vector3.forward, new Vector2(0.5f, 1f), flag);
                int idx = mb.VertexCount;
                mb.AddTriangle(idx - 3, idx - 2, idx - 1);
                mb.AddVertex(a, Vector3.back, Vector2.zero, flag);
                mb.AddVertex(c, Vector3.back, Vector2.right, flag);
                mb.AddVertex(b, Vector3.back, new Vector2(0.5f, 1f), flag);
                int idx2 = mb.VertexCount;
                mb.AddTriangle(idx2 - 3, idx2 - 2, idx2 - 1);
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
            RenderSettings.fogDensity = 0.0028f;
            RenderSettings.fogColor = new Color(0.36f, 0.29f, 0.21f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.41f, 0.47f, 0.61f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.45f, 0.33f);
            RenderSettings.ambientGroundColor = new Color(0.2f, 0.14f, 0.1f);
            RenderSettings.ambientIntensity = 0.9f;
            DynamicGI.UpdateEnvironment();

            // golden sun wash from the skylights
            GameObject moonGo = new GameObject("Workshop Daylight");
            moonGo.transform.SetParent(Root, false);
            moon = moonGo.AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(1f, 0.84f, 0.62f);
            moon.intensity = 0.86f;
            moon.shadows = LightShadows.None;
            moon.shadowStrength = 0.3f;
            moon.shadowBias = 0.025f;
            moon.shadowNormalBias = 0.34f;
            moonGo.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 1f, 0f) - new Vector3(5f, 10f, -4f)).normalized);

            // cool sky fill from the opposite side
            GameObject fillGo = new GameObject("Workshop Sky Fill");
            fillGo.transform.SetParent(Root, false);
            Light fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.78f, 0.83f, 0.94f);
            fill.intensity = 0.2f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.LookRotation((new Vector3(0f, 1.1f, -1.2f) - new Vector3(-4f, 5.5f, 9f)).normalized);

            // warm pendant key light with shadows
            GameObject spotGo = new GameObject("Workshop Lamp");
            spotGo.transform.SetParent(Root, false);
            keySpot = spotGo.AddComponent<Light>();
            keySpot.type = LightType.Spot;
            keySpot.color = new Color(1f, 0.8f, 0.54f);
            keySpot.intensity = 14.5f;
            keySpot.range = 20f;
            keySpot.spotAngle = 114f;
            keySpot.innerSpotAngle = 58f;
            keySpot.shadows = LightShadows.Soft;
            keySpot.transform.position = new Vector3(0f, 4.28f, 0.4f);
            keySpot.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

            // sunny pools from the hall windows
            AddStageSpot(new Vector3(-5.8f, 3.05f, 9.4f), new Vector3(-5.8f, 0f, 4.6f), 11f, 13f, 62f, 34f, new Color(1f, 0.88f, 0.66f), false);
            AddStageSpot(new Vector3(0f, 3.05f, 9.4f), new Vector3(0f, 0f, 4.6f), 12f, 13f, 62f, 34f, new Color(1f, 0.88f, 0.66f), true);
            AddStageSpot(new Vector3(5.8f, 3.05f, 9.4f), new Vector3(5.8f, 0f, 4.6f), 11f, 13f, 62f, 34f, new Color(1f, 0.88f, 0.66f), false);

            // hall pendants
            WorkshopProps.PendantLamp(Builder, m, -5.2f, 1.9f, m.ToyRed);
            WorkshopProps.PendantLamp(Builder, m, 5.2f, 1.9f, m.ToyTeal);
            WorkshopProps.PendantLamp(Builder, m, 0f, -3.4f, m.ToyMustard);
            AddPoint(new Vector3(-5.2f, 2.65f, 1.9f), 2.6f, 10f, new Color(1f, 0.72f, 0.48f));
            AddPoint(new Vector3(5.2f, 2.65f, 1.9f), 2.5f, 10f, new Color(1f, 0.78f, 0.52f));
            AddPoint(new Vector3(0f, 2.7f, -3.4f), 2.2f, 10f, new Color(1f, 0.76f, 0.5f));
            AddPoint(new Vector3(-8.8f, 2.4f, -6.3f), 2.6f, 8f, new Color(1f, 0.7f, 0.48f));
            AddPoint(new Vector3(8.0f, 2.4f, -5.8f), 2.4f, 8f, new Color(0.95f, 0.86f, 0.72f));
            AddPoint(new Vector3(0f, 2.8f, 6.9f), 2.1f, 9f, new Color(1f, 0.72f, 0.42f));
            AddPoint(new Vector3(0f, 2.7f, -8.2f), 1.8f, 8f, new Color(1f, 0.76f, 0.5f));
        }

        private void AddStageSpot(Vector3 position, Vector3 target, float intensity, float range, float angle, float inner,
            Color color, bool shadows)
        {
            GameObject go = new GameObject("Workshop Spot");
            go.transform.SetParent(Root, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation((target - position).normalized);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = angle;
            light.innerSpotAngle = inner;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            if (shadows)
            {
                light.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
                shadowSpots.Add(light);
            }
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
            CreateDust(new Vector3(0f, 2.1f, 0.5f), new Vector3(20f, 3.2f, 16f), 90);
            CreateDust(new Vector3(-18f, 2.1f, 0f), new Vector3(9f, 3.0f, 16f), 30);
            CreateDust(new Vector3(18f, 2.1f, 0f), new Vector3(9f, 3.0f, 16f), 30);
            CreateDust(new Vector3(0f, 2.1f, 16f), new Vector3(20f, 3.0f, 9f), 30);
            CreateDust(new Vector3(0f, 2.1f, -16f), new Vector3(20f, 3.0f, 9f), 30);
        }

        private void CreateDust(Vector3 center, Vector3 size, int maxParticles)
        {
            GameObject go = new GameObject("Workshop Dust");
            go.transform.SetParent(Root, false);
            go.transform.position = center;
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = ps.main;
            main.startLifetime = 9f;
            main.startSpeed = 0.018f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.06f);
            main.startColor = new Color(1f, 0.86f, 0.66f, 0.24f);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            ParticleSystem.EmissionModule emission = ps.emission;
            emission.rateOverTime = maxParticles / 9f;
            ParticleSystem.ShapeModule shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = size;
            ParticleSystemRenderer renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.material = m.Dust;
            renderer.maxParticleSize = 0.04f;
            dust.Add(ps);
        }

        private void AddShaft(Vector3 top, Vector3 bottom, float topWidth, float bottomWidth, Material shaftMaterial)
        {
            GameObject go = new GameObject("Workshop Sun Shaft");
            go.transform.SetParent(Root, false);
            Vector3 axis = (bottom - top);
            Vector3 a = axis.normalized;
            Vector3 side1 = Vector3.Cross(a, Vector3.forward);
            if (side1.sqrMagnitude < 0.01f) side1 = Vector3.Cross(a, Vector3.right);
            side1.Normalize();
            Vector3 side2 = Vector3.Cross(a, side1).normalized;
            MeshBuilder mb = new MeshBuilder();
            for (int p = 0; p < 2; p++)
            {
                Vector3 side = p == 0 ? side1 : side2;
                Vector3 a0 = top - side * (topWidth * 0.5f);
                Vector3 a1 = top + side * (topWidth * 0.5f);
                Vector3 b0 = bottom - side * (bottomWidth * 0.5f);
                Vector3 b1 = bottom + side * (bottomWidth * 0.5f);
                Vector3 n = Vector3.Cross(side, a).normalized;
                mb.AddQuadN(a0, a1, b1, b0, n,
                    new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f), Color.white);
            }
            Mesh mesh = mb.Build("sun shaft");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = shaftMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            shafts.Add(go);
        }

        private void BuildShafts()
        {
            foreach (float x in new[] { -5.8f, 0f, 5.8f })
                AddShaft(new Vector3(x, 3.2f, 9.7f), new Vector3(x, 0.06f, 4.6f), 1.15f, 2.1f, m.SunShaft);
            foreach (float x in new[] { -5.4f, 5.4f })
                AddShaft(new Vector3(x, 4.4f, -0.8f), new Vector3(x + 0.5f, 0.3f, -2.0f), 1.3f, 1.8f, m.SkylightShaft);
            AddShaft(new Vector3(-18f, 4.4f, 0f), new Vector3(-17.5f, 0.3f, 1.2f), 1.3f, 1.8f, m.SkylightShaft);
            AddShaft(new Vector3(18f, 4.4f, 0f), new Vector3(18.5f, 0.3f, -1.2f), 1.3f, 1.8f, m.SkylightShaft);
            AddShaft(new Vector3(0f, 4.4f, -16f), new Vector3(0.5f, 0.3f, -17.2f), 1.4f, 1.9f, m.SkylightShaft);
            AddShaft(new Vector3(0f, 4.4f, 16f), new Vector3(-0.5f, 0.3f, 17.2f), 1.4f, 1.9f, m.SkylightShaft);

            foreach (float x in new[] { -5.8f, 5.8f })
                WorkshopProps.SunPatch(Builder, m, x, 5.0f, 1.6f, 2.0f, 0f);
            WorkshopProps.SunPatch(Builder, m, 0f, 8.4f, 1.4f, 1.4f, 0f);
            foreach (float x in new[] { -5.4f, 5.4f })
                WorkshopProps.SunPatch(Builder, m, x, 1.6f, 2.2f, 1.3f, 0f);
            WorkshopProps.SunPatch(Builder, m, -17.4f, 1.4f, 2.2f, 1.4f, 0f);
            WorkshopProps.SunPatch(Builder, m, 18.6f, -1.4f, 2.2f, 1.4f, 0f);
            WorkshopProps.SunPatch(Builder, m, 0.6f, -17.4f, 2.2f, 1.4f, 0f);
            WorkshopProps.SunPatch(Builder, m, -0.6f, 17.4f, 2.2f, 1.4f, 0f);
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
            float flicker = 0.94f + Mathf.Sin(time * 5.7f) * 0.035f + Mathf.Sin(time * 11.3f + 0.8f) * 0.022f;
            for (int i = 0; i < flickerLights.Count; i++)
                if (flickerLights[i] != null) flickerLights[i].intensity = flickerBase[i] * flicker;
        }

        public void SetShadowQuality(string level)
        {
            bool on = level != "off";
            if (moon != null)
            {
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
