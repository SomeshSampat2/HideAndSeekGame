using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public class MaterialLibrary
    {
        private static readonly Dictionary<Material, Color> BaseColors = new Dictionary<Material, Color>();

        public Material WoodDark, WoodPanel, WoodWalnut, WoodOak, WoodOakLight, WoodToyFloor, WoodPlywood, WoodFloor, WoodBlack;
        public Material Brass, Gold, Iron, Silver, ChandelierGold;
        public Material MarbleCream, MarbleDark, MarbleChecker, MarbleInlay, MarbleGreen;
        public Material WallpaperGreen, WallpaperBlue, WallpaperRed;
        public Material PlasterCream, PlasterWarm, CeilingCream, PlasterToy, ToyPaintSage;
        public Material PaintAqua, PaintEmerald, PaintViolet, PaintCoral, PaintCobalt, PaintSun, PaintCream, TrimWhite, CheckerMint;
        public Material VelvetRed, VelvetGreen, VelvetBlue, VelvetCream;
        public Material LeatherBrown, LeatherGreen;
        public Material RugRed, RugGreen, RugBlue;
        public Material CeramicWhite, CeramicBlue;
        public Material Glass, WindowGlass, Mirror, Paper, WhiteStatue, BlackFabric, Sheer, NightSky, DaySky;
        public Material Flame, FlameOuter, FlameInner, FlameCore, FlameCoreInner, FlameShell, Ember, Candle, LanternGlow, MuzzleGlow;
        public Material BookRed, BookGreen, BookBlue, BookGold, BookBrown, BookCream, BookNavy, BookOchre;
        public Material[] Paintings;
        public Material[] Balloons;
        public Material[] Bunting;
        public Material[] Curtains;
        public Material Dust;
        public Material Shaft;
        public Material VertexColored;
        public Material ToyModel;
        public Material TrainModel;

        public readonly List<Material> All = new List<Material>();
        public Texture2D WeaveNormal;

        private Shader litShader;
        private Shader unlitShader;

        public MaterialLibrary()
        {
            litShader = Shaders.Lit;
            unlitShader = Shaders.Unlit;

            WeaveNormal = LoadGenerated("weave_normal", () => TextureFactory.WeaveNormal().ToTexture("weave_normal", true, true), true);
            Texture2D brushed = LoadGenerated("brushed_normal", () => TextureFactory.BrushedMetalNormal().ToTexture("brushed_normal", true, true), true);
            Texture2D fabric = LoadGenerated("fabric_noise", () => CreateFabricNoise(), false);

            Texture2D darkWood = Load("dark_wood/diff");
            Texture2D darkWoodN = Load("dark_wood/nor");
            Texture2D panel = Load("dark_paneled_wood/diff");
            Texture2D panelN = Load("dark_paneled_wood/nor");
            Texture2D walnut = Load("american_walnut_veneer/diff");
            Texture2D walnutN = Load("american_walnut_veneer/nor");
            Texture2D oak = Load("oak_wood_planks/diff");
            Texture2D oakN = Load("oak_wood_planks/nor");
            Texture2D parquet = Load("herringbone_parquet/diff");
            Texture2D parquetN = Load("herringbone_parquet/nor");
            Texture2D toyFloor = Load("wood_floor/diff");
            Texture2D toyFloorN = Load("wood_floor/nor");
            Texture2D plywood = Load("plywood/diff");
            Texture2D plywoodN = Load("plywood/nor");
            Texture2D toyPlaster = Load("painted_plaster_wall/diff");
            Texture2D toyPlasterN = Load("painted_plaster_wall/nor");
            Texture2D toyAtlas = Resources.Load<Texture2D>("Models/KenneyToyCar/Textures/colormap");
            Texture2D trainAtlas = Resources.Load<Texture2D>("Models/KenneyTrain/Textures/colormap");
            Texture2D marble = Load("marble_01/diff");
            Texture2D marbleN = Load("marble_01/nor");
            Texture2D marbleTiles = Load("marble_tiles/diff");
            Texture2D marbleTilesN = Load("marble_tiles/nor");
            Texture2D leather = Load("brown_leather/diff");
            Texture2D leatherN = Load("brown_leather/nor");
            Texture2D metal = Load("metal_plate/diff");
            Texture2D metalN = Load("metal_plate/nor");
            Texture2D velour = Load("velour_velvet/diff");
            Texture2D velourN = Load("velour_velvet/nor");

            Texture2D damaskGreen = LoadGenerated("damask_green", () => TextureFactory.Damask(MathX.Hex("#1d5a41"), MathX.Hex("#55bd83"), MathX.Hex("#f2ca70"), 3).ToTexture("damask_green", true));
            Texture2D damaskBlue = LoadGenerated("damask_blue", () => TextureFactory.Damask(MathX.Hex("#1c4f78"), MathX.Hex("#4da5d8"), MathX.Hex("#ffd37a"), 5).ToTexture("damask_blue", true));
            Texture2D damaskRed = LoadGenerated("damask_red", () => TextureFactory.Damask(MathX.Hex("#68202e"), MathX.Hex("#c94f68"), MathX.Hex("#f2b968"), 9).ToTexture("damask_red", true));
            Texture2D checker = LoadGenerated("checker_pink", () => TextureFactory.CandyChecker(MathX.Hex("#FF8FBF"), MathX.Hex("#FFF3F8"), 31).ToTexture("checker_pink", true));
            Texture2D checkerMint = LoadGenerated("checker_mint", () => TextureFactory.CandyChecker(MathX.Hex("#4FD9B0"), MathX.Hex("#F2FFF9"), 33).ToTexture("checker_mint", true));
            Texture2D inlay = LoadGenerated("marble_inlay", () => TextureFactory.MarbleInlay().ToTexture("marble_inlay", false));
            Texture2D night = LoadGenerated("night_sky", () => TextureFactory.NightSky().ToTexture("night_sky", false));
            Texture2D day = LoadGenerated("day_sky", () => TextureFactory.DaySky().ToTexture("day_sky", false));
            Texture2D mirrorTex = LoadGenerated("mirror_sheen", () => TextureFactory.MirrorSheen().ToTexture("mirror_sheen", false));
            Texture2D flameTex = LoadGenerated("flame", () => TextureFactory.Flame().ToTexture("flame", false));
            Texture2D rugRedTex = LoadGenerated("rug_candy_pink", () => TextureFactory.Rug(MathX.Hex("#FF6FA8"), MathX.Hex("#7A2BD9"), MathX.Hex("#FFD23F"), MathX.Hex("#FFF1B8"), 14).ToTexture("rug_candy_pink", false), false);
            Texture2D rugGreenTex = LoadGenerated("rug_candy_teal", () => TextureFactory.Rug(MathX.Hex("#19C7B8"), MathX.Hex("#1B4FD6"), MathX.Hex("#FFD23F"), MathX.Hex("#FFF8D0"), 16).ToTexture("rug_candy_teal", false), false);
            Texture2D rugBlueTex = LoadGenerated("rug_candy_violet", () => TextureFactory.Rug(MathX.Hex("#8B5CFF"), MathX.Hex("#FF4FA3"), MathX.Hex("#FFE066"), MathX.Hex("#FFFFFF"), 18).ToTexture("rug_candy_violet", false), false);
            Texture2D[] portraits = new Texture2D[6];
            for (int i = 0; i < 6; i++)
            {
                int index = i;
                portraits[i] = LoadGenerated("portrait_" + i, () => TextureFactory.Portrait(index).ToTexture("portrait_" + i, false));
            }

            WoodDark = Lit("dark wood", darkWood, darkWoodN, MathX.Hex("#b88a68"), 0.58f, 0f, MathX.Hex("#67402a"), 1f);
            WoodPanel = Lit("paneled wood", panel, panelN, MathX.Hex("#a97855"), 0.52f, 0f, MathX.Hex("#573525"), 1f);
            WoodWalnut = Lit("walnut", walnut, walnutN, MathX.Hex("#c08a5f"), 0.48f, 0f, MathX.Hex("#74462c"), 1f);
            WoodOak = Lit("oak floor", oak, oakN, MathX.Hex("#c99f70"), 0.52f, 0f, MathX.Hex("#93683e"), 1f);
            WoodOakLight = Lit("sunlit pine floor", null, null, MathX.Hex("#f6dfae"), 0.28f, 0f, MathX.Hex("#d8b77e"), 0f);
            WoodOakLight.EnableKeyword("_EMISSION");
            WoodOakLight.SetColor("_EmissionColor", new Color(0.14f, 0.1f, 0.045f));
            WoodToyFloor = Lit("toy workshop oak floor", toyFloor, null, Color.white, 0.14f, 0f, MathX.Hex("#d3b283"), 0f);
            WoodPlywood = Lit("toy workshop plywood", plywood, plywoodN, MathX.Hex("#f4ddb8"), 0.38f, 0f, MathX.Hex("#c59662"), 0.48f);
            WoodFloor = Lit("parquet", parquet, parquetN, MathX.Hex("#bd8658"), 0.42f, 0f, MathX.Hex("#805532"), 1f);
            WoodBlack = Lit("ebony", null, brushed, MathX.Hex("#12100e"), 0.82f, 0.1f, MathX.Hex("#0c0b0a"), 0.35f);
            SetOcclusion(WoodDark, "dark_wood/ao", 0.78f);
            SetOcclusion(WoodPanel, "dark_paneled_wood/ao", 0.82f);
            SetOcclusion(WoodWalnut, "american_walnut_veneer/ao", 0.76f);
            SetOcclusion(WoodOak, "oak_wood_planks/ao", 0.76f);
            SetOcclusion(WoodFloor, "herringbone_parquet/ao", 0.8f);
            SetOcclusion(WoodToyFloor, "wood_floor/ao", 0.5f);
            SetOcclusion(WoodPlywood, "plywood/ao", 0.52f);

            Brass = Lit("brass", metal, metalN, MathX.Hex("#b08a3e"), 0.72f, 1f, MathX.Hex("#8a6a2c"), 0.8f);
            Gold = Lit("gold", null, brushed, MathX.Hex("#d8b25a"), 0.78f, 1f, MathX.Hex("#c9a24a"), 0.4f);
            ChandelierGold = Lit("chandelier gold", null, brushed, MathX.Hex("#e0bc6a"), 0.6f, 0.5f, MathX.Hex("#c9a24a"), 0.35f);
            Iron = Lit("iron", metal, metalN, MathX.Hex("#3a3a3e"), 0.55f, 0.9f, MathX.Hex("#1c1c1f"), 0.9f);
            Silver = Lit("silver", null, brushed, MathX.Hex("#c8ccd2"), 0.7f, 1f, MathX.Hex("#b9bec6"), 0.4f);
            SetOcclusion(Brass, "metal_plate/ao", 0.55f);
            SetOcclusion(Iron, "metal_plate/ao", 0.75f);

            MarbleCream = Lit("cream marble", marble, marbleN, MathX.Hex("#d8d2c4"), 0.53f, 0f, MathX.Hex("#cfc8b8"), 1f);
            MarbleDark = Lit("dark marble", marbleTiles, marbleTilesN, MathX.Hex("#3a3733"), 0.5f, 0f, MathX.Hex("#2a2825"), 1f);
            MarbleChecker = Lit("candy checker pink", checker, null, Color.white, 0.55f, 0f, MathX.Hex("#FFC1DB"), 0f);
            CheckerMint = Lit("candy checker mint", checkerMint, null, Color.white, 0.55f, 0f, MathX.Hex("#A7ECD4"), 0f);
            MarbleInlay = Lit("marble inlay", inlay, marbleN, Color.white, 0.52f, 0f, new Color(0.65f, 0.62f, 0.56f), 0.6f);
            MarbleGreen = Lit("green marble", marble, marbleN, new Color(0.4f, 0.6f, 0.5f), 0.5f, 0f, MathX.Hex("#3f6b54"), 1f);
            SetOcclusion(MarbleCream, "marble_01/ao", 0.58f);
            SetOcclusion(MarbleDark, "marble_tiles/ao", 0.68f);
            SetOcclusion(MarbleGreen, "marble_01/ao", 0.55f);

            WallpaperGreen = Lit("emerald damask", damaskGreen, WeaveNormal, Color.white, 0.38f, 0f, MathX.Hex("#22382a"), 0.5f);
            WallpaperBlue = Lit("sapphire damask", damaskBlue, WeaveNormal, Color.white, 0.38f, 0f, MathX.Hex("#1d3049"), 0.5f);
            WallpaperRed = Lit("burgundy damask", damaskRed, WeaveNormal, Color.white, 0.38f, 0f, MathX.Hex("#3a2022"), 0.5f);

            PlasterCream = Lit("plaster", null, WeaveNormal, MathX.Hex("#e2d5b8"), 0.2f, 0f, MathX.Hex("#d8cbae"), 0.3f);
            PlasterWarm = Lit("warm plaster", null, WeaveNormal, MathX.Hex("#dabd94"), 0.24f, 0f, MathX.Hex("#d0b48a"), 0.3f);
            CeilingCream = Lit("ceiling", null, null, MathX.Hex("#fff8ea"), 0.02f, 0f, MathX.Hex("#f3ead8"), 0f);
            PlasterToy = Lit("toyroom painted plaster", toyPlaster, toyPlasterN, MathX.Hex("#ffe38c"), 0.18f, 0f, MathX.Hex("#ffd86e"), 0.48f);
            SetOcclusion(PlasterToy, "painted_plaster_wall/ao", 0.54f);
            ToyPaintSage = Lit("toyroom turquoise paint", fabric, WeaveNormal, MathX.Hex("#43d1c0"), 0.16f, 0f, MathX.Hex("#43d1c0"), 0.35f);
            PaintAqua = Lit("paint aqua", null, WeaveNormal, MathX.Hex("#2CC9C0"), 0.22f, 0f, MathX.Hex("#2CC9C0"), 0.3f);
            PaintEmerald = Lit("paint emerald", null, WeaveNormal, MathX.Hex("#2FCB7A"), 0.22f, 0f, MathX.Hex("#2FCB7A"), 0.3f);
            PaintViolet = Lit("paint violet", null, WeaveNormal, MathX.Hex("#8F63F2"), 0.22f, 0f, MathX.Hex("#8F63F2"), 0.3f);
            PaintCoral = Lit("paint coral", null, WeaveNormal, MathX.Hex("#FF6B7F"), 0.22f, 0f, MathX.Hex("#FF6B7F"), 0.3f);
            PaintCobalt = Lit("paint cobalt", null, WeaveNormal, MathX.Hex("#3E7BFA"), 0.22f, 0f, MathX.Hex("#3E7BFA"), 0.3f);
            PaintSun = Lit("paint sun", null, WeaveNormal, MathX.Hex("#FFC93C"), 0.22f, 0f, MathX.Hex("#FFC93C"), 0.3f);
            PaintCream = Lit("paint cream", null, WeaveNormal, MathX.Hex("#FFF3DC"), 0.25f, 0f, MathX.Hex("#FFF3DC"), 0.3f);
            TrimWhite = Lit("trim white", null, WeaveNormal, MathX.Hex("#FFF8EC"), 0.35f, 0f, MathX.Hex("#FFF8EC"), 0.2f);
            ToyModel = Lit("kenney toy color atlas", toyAtlas, null, Color.white, 0.48f, 0f, Color.white, 0f);
            TrainModel = Lit("kenney train color atlas", trainAtlas, null, Color.white, 0.42f, 0f, Color.white, 0f);

            VelvetRed = Lit("red velvet", velour, velourN, new Color(0.85f, 0.78f, 0.78f), 0.15f, 0f, MathX.Hex("#7a1f26"), 0.45f);
            VelvetGreen = Lit("green velvet", fabric, WeaveNormal, MathX.Hex("#38D58A"), 0.15f, 0f, MathX.Hex("#2FB873"), 0.45f);
            VelvetBlue = Lit("blue velvet", fabric, WeaveNormal, MathX.Hex("#3E8BFF"), 0.15f, 0f, MathX.Hex("#3573DB"), 0.45f);
            VelvetCream = Lit("cream velvet", fabric, WeaveNormal, MathX.Hex("#FFE9B8"), 0.18f, 0f, MathX.Hex("#E8D3A0"), 0.45f);
            SetOcclusion(VelvetRed, "velour_velvet/ao", 0.72f);

            LeatherBrown = Lit("brown leather", leather, leatherN, MathX.Hex("#976640"), 0.35f, 0f, MathX.Hex("#754c2e"), 1f);
            LeatherGreen = Lit("green leather", leather, leatherN, MathX.Hex("#527a50"), 0.35f, 0f, MathX.Hex("#405e3e"), 1f);
            SetOcclusion(LeatherBrown, "brown_leather/ao", 0.72f);
            SetOcclusion(LeatherGreen, "brown_leather/ao", 0.72f);

            RugRed = Lit("pink rug", rugRedTex, WeaveNormal, Color.white, 0.08f, 0f, MathX.Hex("#FF6FA8"), 0.5f);
            RugGreen = Lit("teal rug", rugGreenTex, WeaveNormal, Color.white, 0.08f, 0f, MathX.Hex("#19C7B8"), 0.5f);
            RugBlue = Lit("violet rug", rugBlueTex, WeaveNormal, Color.white, 0.08f, 0f, MathX.Hex("#8B5CFF"), 0.5f);

            CeramicWhite = Lit("porcelain", null, WeaveNormal, MathX.Hex("#e8e2d6"), 0.42f, 0f, MathX.Hex("#e0d8c8"), 0.1f);
            CeramicBlue = Lit("blue porcelain", null, WeaveNormal, MathX.Hex("#3E8BFF"), 0.42f, 0f, MathX.Hex("#3573DB"), 0.1f);
            Glass = Lit("glass", null, null, new Color(0.75f, 0.85f, 1f, 0.28f), 0.95f, 0f, new Color(0.6f, 0.75f, 0.9f, 0.3f), 1f);
            MakeTransparent(Glass, 0.22f);
            WindowGlass = Unlit("window glass", new Color(0.58f, 0.72f, 0.88f, 0.1f));
            MakeTransparent(WindowGlass, 0.1f);
            WindowGlass.SetFloat("_ZWrite", 0f);
            WindowGlass.renderQueue = 3000;
            Mirror = Lit("mirror", mirrorTex, null, Color.white, 0.9f, 0.3f, MathX.Hex("#9aa8b2"), 1f);
            Paper = Lit("paper", null, WeaveNormal, MathX.Hex("#e8dfc8"), 0.1f, 0f, MathX.Hex("#e0d7c0"), 0.3f);
            WhiteStatue = Lit("statue", null, WeaveNormal, MathX.Hex("#ded6c6"), 0.45f, 0f, MathX.Hex("#d6cebe"), 0.25f);
            BlackFabric = Lit("black fabric", fabric, WeaveNormal, MathX.Hex("#141416"), 0.2f, 0f, MathX.Hex("#101012"), 0.4f);
            Sheer = Lit("sheer", null, WeaveNormal, new Color(0.92f, 0.9f, 0.84f, 0.34f), 0.2f, 0f, new Color(0.92f, 0.9f, 0.84f), 0.3f);
            MakeTransparent(Sheer, 0.34f);
            NightSky = Unlit("night sky", Color.white);
            NightSky.SetTexture("_BaseMap", night);
            NightSky.SetTexture("_MainTex", night);
            DaySky = Unlit("day sky", Color.white);
            DaySky.SetTexture("_BaseMap", day);
            DaySky.SetTexture("_MainTex", day);

            Flame = Unlit("flame", new Color(1f, 0.66f, 0.32f) * 3.2f);
            FlameOuter = UnlitTransparent("flame outer", new Color(2.8f, 0.72f, 0.05f, 0.92f), flameTex);
            FlameOuter.SetFloat("_Cull", 0f);
            FlameInner = UnlitTransparent("flame inner", new Color(4.6f, 2.55f, 0.52f, 0.96f), flameTex);
            FlameInner.SetFloat("_Cull", 0f);
            FlameCore = Unlit("flame core orange", new Color(1.45f, 0.34f, 0.018f));
            FlameCoreInner = Unlit("flame core yellow", new Color(1.55f, 1.02f, 0.18f));
            FlameShell = UnlitTransparent("flame shell orange", new Color(2.35f, 0.48f, 0.025f, 0.68f), Texture2D.whiteTexture);
            FlameShell.SetFloat("_Cull", 0f);
            Ember = Unlit("ember", new Color(1f, 0.32f, 0.08f) * 2.2f);
            Candle = Lit("candle", null, null, MathX.Hex("#f0e2c0"), 0.5f, 0f, MathX.Hex("#e8dab8"), 1f);
            LanternGlow = Unlit("lantern glow", new Color(1f, 0.78f, 0.42f) * 4.2f);
            MuzzleGlow = Unlit("muzzle glow", new Color(1f, 0.75f, 0.35f) * 5f);

            BookRed = Lit("book red", null, WeaveNormal, MathX.Hex("#FF4D6D"), 0.5f, 0f, MathX.Hex("#FF4D6D"), 0.3f);
            BookGreen = Lit("book green", null, WeaveNormal, MathX.Hex("#2FCB7A"), 0.5f, 0f, MathX.Hex("#2FCB7A"), 0.3f);
            BookBlue = Lit("book blue", null, WeaveNormal, MathX.Hex("#3E7BFA"), 0.5f, 0f, MathX.Hex("#3E7BFA"), 0.3f);
            BookGold = Lit("book gold", null, WeaveNormal, MathX.Hex("#FFC93C"), 0.6f, 0.2f, MathX.Hex("#FFC93C"), 0.3f);
            BookBrown = Lit("book brown", null, WeaveNormal, MathX.Hex("#FF8A3D"), 0.5f, 0f, MathX.Hex("#FF8A3D"), 0.3f);
            BookCream = Lit("book cream", null, WeaveNormal, MathX.Hex("#FFF3DC"), 0.45f, 0f, MathX.Hex("#FFF3DC"), 0.3f);
            BookNavy = Lit("book navy", null, WeaveNormal, MathX.Hex("#7A5CFF"), 0.5f, 0f, MathX.Hex("#7A5CFF"), 0.3f);
            BookOchre = Lit("book ochre", null, WeaveNormal, MathX.Hex("#19C7B8"), 0.55f, 0f, MathX.Hex("#19C7B8"), 0.3f);

            Paintings = new Material[6];
            for (int i = 0; i < 6; i++) Paintings[i] = Lit("portrait " + i, portraits[i], null, Color.white, 0.35f, 0f, new Color(0.3f, 0.22f, 0.15f), 1f);

            Color[] balloonColors =
            {
                MathX.Hex("#ff4f7a"), MathX.Hex("#35d889"), MathX.Hex("#ffd54a"), MathX.Hex("#38bdf8"),
                MathX.Hex("#c77dff"), MathX.Hex("#ff8a3d"), MathX.Hex("#4ade80"), MathX.Hex("#9f7cff")
            };
            Balloons = new Material[balloonColors.Length];
            for (int i = 0; i < balloonColors.Length; i++)
                Balloons[i] = Lit("balloon " + i, null, null, balloonColors[i], 0.92f, 0f, balloonColors[i], 1f);

            Color[] buntingColors =
            {
                MathX.Hex("#ff5c7a"), MathX.Hex("#ffd54a"), MathX.Hex("#3ddc97"), MathX.Hex("#38bdf8"), MathX.Hex("#fff0c8")
            };
            Bunting = new Material[buntingColors.Length];
            for (int i = 0; i < buntingColors.Length; i++)
                Bunting[i] = Lit("bunting " + i, fabric, WeaveNormal, buntingColors[i], 0.2f, 0f, buntingColors[i], 0.3f);

            Color[] curtainColors =
            {
                MathX.Hex("#FF5A7A"), MathX.Hex("#FFB43C"), MathX.Hex("#7A5CFF"), MathX.Hex("#2CC9C0")
            };
            Curtains = new Material[curtainColors.Length];
            for (int i = 0; i < curtainColors.Length; i++)
                Curtains[i] = Lit("curtain " + i, fabric, WeaveNormal, curtainColors[i], 0.12f, 0f, curtainColors[i], 0.5f);

            Texture2D soft = LoadGenerated("soft_circle", () => TextureFactory.SoftCircle(64).ToTexture("soft_circle", false));
            Dust = UnlitTransparent("dust", new Color(1f, 0.92f, 0.78f, 0.35f), soft);
            Shaft = UnlitTransparent("light shaft", new Color(0.72f, 0.82f, 1f, 0.06f), LoadGenerated("shaft", () => CreateShaft()));
            Shaft.SetFloat("_Cull", 0f);
            Shaft.SetFloat("_Surface", 1f);
            Shaft.renderQueue = 3000;

            Shader vertexShader = Shaders.Vertex;
            if (vertexShader == null) vertexShader = litShader;
            VertexColored = new Material(vertexShader) { name = "vertex lit" };
            VertexColored.SetColor("_BaseColor", Color.white);
            BaseColors[VertexColored] = Color.white;

            All.AddRange(new[]
            {
                WoodDark, WoodPanel, WoodWalnut, WoodOak, WoodOakLight, WoodToyFloor, WoodPlywood, WoodFloor, WoodBlack, Brass, Gold, Iron, Silver, ChandelierGold,
                MarbleCream, MarbleDark, MarbleChecker, MarbleInlay, MarbleGreen, WallpaperGreen, WallpaperBlue, WallpaperRed,
                PlasterCream, PlasterWarm, CeilingCream, PlasterToy, ToyPaintSage, VelvetRed, VelvetGreen, VelvetBlue, VelvetCream,
                LeatherBrown, LeatherGreen, RugRed, RugGreen, RugBlue, CeramicWhite, CeramicBlue, Glass, WindowGlass, Mirror,
                Paper, WhiteStatue, BlackFabric, Sheer, NightSky, DaySky, ToyModel, TrainModel, Flame, Ember, Candle, LanternGlow, MuzzleGlow, Dust, Shaft
            });
            All.AddRange(new[] { BookRed, BookGreen, BookBlue, BookGold, BookBrown, BookCream, BookNavy, BookOchre });
            All.AddRange(new[] { PaintAqua, PaintEmerald, PaintViolet, PaintCoral, PaintCobalt, PaintSun, PaintCream, TrimWhite, CheckerMint });
            All.AddRange(Paintings);
            All.AddRange(Balloons);
            All.AddRange(Bunting);
            All.AddRange(Curtains);
        }

        public Color BaseColor(Material material)
        {
            return BaseColors.TryGetValue(material, out Color c) ? c : Color.gray;
        }

        public static Color BaseColorOf(Material material, Color fallback)
        {
            if (material != null && BaseColors.TryGetValue(material, out Color c)) return c;
            return fallback;
        }

        private Texture2D Load(string path)
        {
            Texture2D tex = Resources.Load<Texture2D>("Textures/" + path);
            if (tex == null)
            {
                Debug.LogWarning("Missing texture: " + path);
                tex = Texture2D.whiteTexture;
            }
            return tex;
        }

        private Texture2D LoadGenerated(string name, System.Func<Texture2D> generate, bool repeat = true)
        {
            Texture2D tex = Resources.Load<Texture2D>("Generated/" + name);
            if (tex != null)
            {
                tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                return tex;
            }
            tex = generate();
            tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            return tex;
        }

        private void SetOcclusion(Material material, string path, float strength)
        {
            if (material == null) return;
            Texture2D occlusion = Load(path);
            if (occlusion == null || occlusion == Texture2D.whiteTexture) return;
            material.SetTexture("_OcclusionMap", occlusion);
            material.SetFloat("_OcclusionStrength", strength);
            material.EnableKeyword("_OCCLUSIONMAP");
        }

        private Material Lit(string name, Texture2D albedo, Texture2D normal, Color tint, float smoothness, float metallic,
            Color baseColor, float normalScale = 1f)
        {
            Material m = new Material(litShader) { name = name };
            m.SetColor("_BaseColor", tint);
            if (albedo != null) m.SetTexture("_BaseMap", albedo);
            if (normal != null)
            {
                m.SetTexture("_BumpMap", normal);
                m.SetFloat("_BumpScale", normalScale);
                m.EnableKeyword("_NORMALMAP");
            }
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_SpecularHighlights", 1f);
            m.SetFloat("_EnvironmentReflections", 1f);
            BaseColors[m] = baseColor;
            return m;
        }

        private Material Unlit(string name, Color color)
        {
            Material m = new Material(unlitShader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            BaseColors[m] = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), 1f);
            return m;
        }

        private Material UnlitTransparent(string name, Color color, Texture2D texture)
        {
            Material m = new Material(unlitShader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", texture);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = 3000;
            BaseColors[m] = color;
            return m;
        }

        private void MakeTransparent(Material m, float alpha)
        {
            Color c = m.GetColor("_BaseColor");
            c.a = alpha;
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
        }

        private Texture2D CreateFabricNoise()
        {
            PixelCanvas c = new PixelCanvas(256, 256, new Color(0.8f, 0.8f, 0.8f));
            Rng rng = new Rng(91);
            for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.25f + rng.Next() * 0.12f;
                c.Set(x, y, new Color(0.62f + n, 0.62f + n, 0.62f + n));
            }
            Texture2D tex = c.ToTexture("fabric_noise", true);
            return tex;
        }

        private Texture2D CreateShaft()
        {
            PixelCanvas c = new PixelCanvas(128, 256, new Color(0, 0, 0, 0));
            for (int y = 0; y < 256; y++)
            for (int x = 0; x < 128; x++)
            {
                float u = x / 128f;
                float v = y / 256f;
                float edge = Mathf.SmoothStep(0f, 0.22f, u) * Mathf.SmoothStep(0f, 0.22f, 1f - u);
                float fade = Mathf.SmoothStep(0f, 0.2f, v) * Mathf.SmoothStep(0f, 0.4f, 1f - v);
                c.Set(x, y, new Color(1f, 1f, 1f, edge * fade * 0.55f));
            }
            return c.ToTexture("shaft", false);
        }
    }
}
