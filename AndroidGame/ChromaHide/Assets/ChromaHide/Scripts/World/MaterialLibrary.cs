using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public class MaterialLibrary
    {
        private static readonly Dictionary<Material, Color> BaseColors = new Dictionary<Material, Color>();

        public Material WoodDark, WoodPanel, WoodWalnut, WoodOak, WoodOakLight, WoodToyFloor, WoodPlywood, WoodFloor, WoodBlack;
        public Material Brass, Gold, Iron, Silver, ChandelierGold, Crystal;
        public Material MarbleCream, MarbleDark, MarbleChecker, MarbleInlay, MarbleGreen, CheckerMint, CheckerGallery, StoneCellar;
        public Material WallpaperGold, WallpaperGreen, WallpaperBlue, WallpaperRed, WallpaperTeal;
        public Material PlasterCream, PlasterWarm, CeilingCream, PlasterToy, ToyPaintSage;
        public Material FoyerPlaster, GalleryPlaster, PantryPlaster, KitchenPlaster, KitchenFloor;
        public Material WallPaint, PaintAqua, PaintEmerald, PaintViolet, PaintCoral, PaintCobalt, PaintSun, PaintCream, TrimWhite;
        public Material VelvetRed, VelvetGreen, VelvetBlue, VelvetCream;
        public Material LeatherBrown, LeatherGreen;
        public Material RugRed, RugGreen, RugBlue, RugGold, RugRunnerRed, RugRunnerBlue;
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

        // Toymaker's Workshop: painted storybook set
        public Material QuiltStar, QuiltWarm, QuiltBlue, QuiltGreen;
        public Material WainscotTeal, CeilingPlanks, WallpaperToys;
        public Material GiftWrapStripes, GiftWrapDots, GiftWrapStars;
        public Material GinghamRed, GinghamTeal;
        public Material BlueprintHorse, BlueprintBear, BlueprintTrain, BlueprintPuppet;
        public Material PuppetBackdrop;
        public Material SignWorkshop, SignTheatre, SignPaint, SignTrains, SignPuppets, SignPacking, SignWorkbenches;
        public Material PaintSplats;
        public Material EaselPainting, SunPatch, SunShaft, SkylightShaft;
        public Material LanternPaper, WarmBulb, FairyLight;
        public Material FurBrown, FurCream;
        public Material WoodBeam;
        public Material ToyRed, ToyMustard, ToyTeal, ToyCobalt, ToySage, ToyRose, ToyPlum, ToyCream, ToyOrange;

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

            Texture2D damaskGold = LoadGenerated("damask_gold", () => TextureFactory.Damask(MathX.Hex("#6f5223"), MathX.Hex("#bd9245"), MathX.Hex("#e3c98a"), 3).ToTexture("damask_gold", true));
            Texture2D damaskGreen = LoadGenerated("damask_green", () => TextureFactory.Damask(MathX.Hex("#14382c"), MathX.Hex("#2f7257"), MathX.Hex("#b69454"), 5).ToTexture("damask_green", true));
            Texture2D damaskBlue = LoadGenerated("damask_blue", () => TextureFactory.Damask(MathX.Hex("#152c4d"), MathX.Hex("#2f5f92"), MathX.Hex("#c0a268"), 7).ToTexture("damask_blue", true));
            Texture2D damaskRed = LoadGenerated("damask_red", () => TextureFactory.Damask(MathX.Hex("#47161c"), MathX.Hex("#90333a"), MathX.Hex("#c4a05a"), 9).ToTexture("damask_red", true));
            Texture2D damaskTeal = LoadGenerated("damask_teal", () => TextureFactory.Damask(MathX.Hex("#12393e"), MathX.Hex("#2b7074"), MathX.Hex("#c2a96b"), 11).ToTexture("damask_teal", true));
            Texture2D checker = LoadGenerated("checker", () => TextureFactory.CheckerMarble().ToTexture("checker", true));
            Texture2D checkerHall = LoadGenerated("checker_hall", () => TextureFactory.CheckerMarble().ToTexture("checker_hall", true));
            Texture2D checkerGallery = LoadGenerated("checker_gallery", () => TextureFactory.CheckerMarble().ToTexture("checker_gallery", true));
            Texture2D stoneTex = LoadGenerated("stone_cellar", () => TextureFactory.Damask(MathX.Hex("#4d4438"), MathX.Hex("#6a5d4c"), MathX.Hex("#8a7c66"), 13).ToTexture("stone_cellar", true));
            Texture2D stoneNormal = LoadGenerated("stone_cellar_normal", () => TextureFactory.WeaveNormal().ToTexture("stone_cellar_normal", true, true), true);
            Texture2D plasterTex = LoadGenerated("plaster", () => TextureFactory.SoftCircle(64).ToTexture("plaster", true));
            Texture2D plasterNormal = LoadGenerated("plaster_normal", () => TextureFactory.WeaveNormal().ToTexture("plaster_normal", true, true), true);
            Texture2D inlay = LoadGenerated("marble_inlay", () => TextureFactory.MarbleInlay().ToTexture("marble_inlay", false));
            Texture2D night = LoadGenerated("night_sky", () => TextureFactory.NightSky().ToTexture("night_sky", false));
            Texture2D day = LoadGenerated("day_sky", () => TextureFactory.DaySky().ToTexture("day_sky", false));
            Texture2D mirrorTex = LoadGenerated("mirror_sheen", () => TextureFactory.MirrorSheen().ToTexture("mirror_sheen", false));
            Texture2D flameTex = LoadGenerated("flame", () => TextureFactory.Flame().ToTexture("flame", false));
            Texture2D rugRedTex = LoadGenerated("rug_red", () => TextureFactory.Rug(MathX.Hex("#5e1c22"), MathX.Hex("#17233b"), MathX.Hex("#c5a45a"), MathX.Hex("#e0cfa8"), 4).ToTexture("rug_red", false), false);
            Texture2D rugGreenTex = LoadGenerated("rug_green", () => TextureFactory.Rug(MathX.Hex("#1c3a2c"), MathX.Hex("#121c17"), MathX.Hex("#b9974c"), MathX.Hex("#d9c69a"), 6).ToTexture("rug_green", false), false);
            Texture2D rugBlueTex = LoadGenerated("rug_blue", () => TextureFactory.Rug(MathX.Hex("#1b2d4a"), MathX.Hex("#121a28"), MathX.Hex("#b9974c"), MathX.Hex("#d6c8a8"), 8).ToTexture("rug_blue", false), false);
            Texture2D rugGoldTex = LoadGenerated("rug_gold", () => TextureFactory.Rug(MathX.Hex("#6b4a1f"), MathX.Hex("#3a1c18"), MathX.Hex("#c5a45a"), MathX.Hex("#e0cfa8"), 10).ToTexture("rug_gold", false), false);
            Texture2D rugRunnerRedTex = LoadGenerated("rug_runner_red", () => TextureFactory.Rug(MathX.Hex("#5e1c22"), MathX.Hex("#17233b"), MathX.Hex("#c5a45a"), MathX.Hex("#e0cfa8"), 12).ToTexture("rug_runner_red", false), false);
            Texture2D rugRunnerBlueTex = LoadGenerated("rug_runner_blue", () => TextureFactory.Rug(MathX.Hex("#1b2d4a"), MathX.Hex("#121a28"), MathX.Hex("#b9974c"), MathX.Hex("#d6c8a8"), 14).ToTexture("rug_runner_blue", false), false);
            Texture2D[] portraits = new Texture2D[8];
            for (int i = 0; i < 8; i++)
            {
                int index = i;
                portraits[i] = LoadGenerated("portrait_" + i, () => TextureFactory.Portrait(index).ToTexture("portrait_" + i, false), false);
            }

            WoodDark = Lit("dark wood", darkWood, darkWoodN, MathX.Hex("#b88a68"), 0.58f, 0f, MathX.Hex("#67402a"), 1f);
            WoodPanel = Lit("paneled wood", panel, panelN, MathX.Hex("#a97855"), 0.52f, 0f, MathX.Hex("#573525"), 1f);
            WoodWalnut = Lit("walnut", walnut, walnutN, MathX.Hex("#c08a5f"), 0.48f, 0f, MathX.Hex("#74462c"), 1f);
            WoodOak = Lit("oak floor", oak, oakN, MathX.Hex("#a88660"), 0.52f, 0f, MathX.Hex("#93683e"), 1f);
            WoodOakLight = Lit("aged pine", null, null, MathX.Hex("#b39a6c"), 0.28f, 0f, MathX.Hex("#a88a58"), 0f);
            WoodToyFloor = Lit("toy workshop oak floor", toyFloor, toyFloorN, new Color(1.04f, 0.96f, 0.84f), 0.36f, 0f, MathX.Hex("#a97747"), 0.85f);
            WoodPlywood = Lit("toy workshop plywood", plywood, plywoodN, new Color(1.06f, 0.93f, 0.76f), 0.32f, 0f, MathX.Hex("#b98a5c"), 0.7f);
            WoodFloor = Lit("parquet", parquet, parquetN, MathX.Hex("#a5764c"), 0.54f, 0f, MathX.Hex("#805532"), 1f);
            WoodBlack = Lit("ebony", null, brushed, MathX.Hex("#12100e"), 0.82f, 0.1f, MathX.Hex("#0c0b0a"), 0.35f);
            SetOcclusion(WoodDark, "dark_wood/ao", 0.78f);
            SetOcclusion(WoodPanel, "dark_paneled_wood/ao", 0.82f);
            SetOcclusion(WoodWalnut, "american_walnut_veneer/ao", 0.76f);
            SetOcclusion(WoodOak, "oak_wood_planks/ao", 0.76f);
            SetOcclusion(WoodFloor, "herringbone_parquet/ao", 0.8f);
            SetOcclusion(WoodToyFloor, "wood_floor/ao", 0.55f);
            SetOcclusion(WoodPlywood, "plywood/ao", 0.55f);
            WoodBeam = Lit("workshop beam timber", darkWood, darkWoodN, MathX.Hex("#c98e62"), 0.3f, 0f, MathX.Hex("#6f4129"), 0.85f);
            SetOcclusion(WoodBeam, "dark_wood/ao", 0.75f);

            Brass = Lit("brass", metal, metalN, MathX.Hex("#b08a3e"), 0.72f, 1f, MathX.Hex("#8a6a2c"), 0.8f);
            Gold = Lit("gold", null, brushed, MathX.Hex("#d8b25a"), 0.78f, 1f, MathX.Hex("#c9a24a"), 0.4f);
            ChandelierGold = Lit("chandelier gold", null, brushed, MathX.Hex("#e6c476"), 0.72f, 0.72f, MathX.Hex("#c9a24a"), 0.35f);
            Crystal = Lit("crystal", null, brushed, new Color(0.93f, 0.96f, 1f), 0.94f, 0.05f, new Color(0.9f, 0.94f, 1f), 0.15f);
            Emissive(Crystal, new Color(0.26f, 0.25f, 0.21f));
            Iron = Lit("iron", metal, metalN, MathX.Hex("#3a3a3e"), 0.55f, 0.9f, MathX.Hex("#1c1c1f"), 0.9f);
            Silver = Lit("silver", null, brushed, MathX.Hex("#c8ccd2"), 0.7f, 1f, MathX.Hex("#b9bec6"), 0.4f);
            SetOcclusion(Brass, "metal_plate/ao", 0.55f);
            SetOcclusion(Iron, "metal_plate/ao", 0.75f);

            MarbleCream = Lit("cream marble", marble, marbleN, MathX.Hex("#c8c1b1"), 0.56f, 0f, MathX.Hex("#cfc8b8"), 0.85f);
            MarbleDark = Lit("dark marble", marbleTiles, marbleTilesN, MathX.Hex("#4a4540"), 0.54f, 0f, MathX.Hex("#2a2825"), 1f);
            MarbleChecker = Lit("marble checker", checker, null, Color.white, 0.66f, 0f, MathX.Hex("#8a867c"), 0f);
            CheckerMint = Lit("hall marble checker", checkerHall, null, Color.white, 0.64f, 0f, MathX.Hex("#6c6a64"), 0f);
            CheckerGallery = Lit("gallery marble checker", checkerGallery, null, Color.white, 0.64f, 0f, MathX.Hex("#666a6e"), 0f);
            MarbleInlay = Lit("marble inlay", inlay, marbleN, Color.white, 0.58f, 0f, new Color(0.65f, 0.62f, 0.56f), 0.3f);
            MarbleGreen = Lit("green marble", marble, marbleN, new Color(0.4f, 0.62f, 0.5f), 0.55f, 0f, MathX.Hex("#3f6b54"), 1f);
            StoneCellar = Lit("cellar stone", stoneTex, stoneNormal, new Color(1f, 0.95f, 0.88f), 0.2f, 0f, MathX.Hex("#6b6252"), 0.9f);
            KitchenFloor = Lit("kitchen flagstone", stoneTex, stoneNormal, new Color(1.04f, 0.97f, 0.86f), 0.24f, 0f, MathX.Hex("#a38b6b"), 0.8f);
            SetOcclusion(MarbleCream, "marble_01/ao", 0.58f);
            SetOcclusion(MarbleDark, "marble_tiles/ao", 0.68f);
            SetOcclusion(MarbleGreen, "marble_01/ao", 0.55f);

            WallpaperGold = Lit("antique gold damask", damaskGold, WeaveNormal, new Color(1f, 0.98f, 0.94f), 0.44f, 0f, MathX.Hex("#6f5223"), 0.45f);
            WallpaperGreen = Lit("emerald damask", damaskGreen, WeaveNormal, Color.white, 0.4f, 0f, MathX.Hex("#14382c"), 0.45f);
            WallpaperBlue = Lit("sapphire damask", damaskBlue, WeaveNormal, Color.white, 0.4f, 0f, MathX.Hex("#152c4d"), 0.45f);
            WallpaperRed = Lit("burgundy damask", damaskRed, WeaveNormal, Color.white, 0.4f, 0f, MathX.Hex("#47161c"), 0.45f);
            WallpaperTeal = Lit("peacock damask", damaskTeal, WeaveNormal, Color.white, 0.4f, 0f, MathX.Hex("#12393e"), 0.45f);

            PlasterCream = Lit("plaster", null, WeaveNormal, MathX.Hex("#bfb299"), 0.2f, 0f, MathX.Hex("#b5a88e"), 0.3f);
            PlasterWarm = Lit("tray plaster", plasterTex, plasterNormal, MathX.Hex("#d9c9a8"), 0.24f, 0f, MathX.Hex("#cdbb98"), 0.45f);
            CeilingCream = Lit("ceiling", null, null, MathX.Hex("#b9ad96"), 0.02f, 0f, MathX.Hex("#b9ad96"), 0f);
            PlasterToy = Lit("toyroom painted plaster", toyPlaster, toyPlasterN, MathX.Hex("#b3a587"), 0.18f, 0f, MathX.Hex("#a99c80"), 0.48f);
            SetOcclusion(PlasterToy, "painted_plaster_wall/ao", 0.54f);
            ToyPaintSage = Lit("toyroom slate paint", fabric, WeaveNormal, MathX.Hex("#44514a"), 0.16f, 0f, MathX.Hex("#44514a"), 0.35f);
            FoyerPlaster = Lit("foyer cream plaster", plasterTex, plasterNormal, MathX.Hex("#e7d8ba"), 0.26f, 0f, MathX.Hex("#dfd0b2"), 0.5f);
            GalleryPlaster = Lit("gallery peacock plaster", plasterTex, plasterNormal, MathX.Hex("#6e989e"), 0.26f, 0f, MathX.Hex("#6e989e"), 0.5f);
            PantryPlaster = Lit("pantry warm plaster", plasterTex, plasterNormal, MathX.Hex("#e6d4b0"), 0.22f, 0f, MathX.Hex("#dcc8a2"), 0.5f);
            KitchenPlaster = Lit("kitchen sage plaster", plasterTex, plasterNormal, MathX.Hex("#c9c6a4"), 0.22f, 0f, MathX.Hex("#beb995"), 0.5f);
            WallPaint = Lit("wall paint", plasterTex, WeaveNormal, MathX.Hex("#8d8674"), 0.22f, 0f, MathX.Hex("#8d8674"), 0.35f);
            PaintAqua = Lit("paint aqua", null, WeaveNormal, MathX.Hex("#63a9a3"), 0.3f, 0f, MathX.Hex("#63a9a3"), 0.25f);
            PaintEmerald = Lit("paint emerald", null, WeaveNormal, MathX.Hex("#35775a"), 0.3f, 0f, MathX.Hex("#35775a"), 0.25f);
            PaintViolet = Lit("paint violet", null, WeaveNormal, MathX.Hex("#75558f"), 0.3f, 0f, MathX.Hex("#75558f"), 0.25f);
            PaintCoral = Lit("paint coral", null, WeaveNormal, MathX.Hex("#c4725f"), 0.3f, 0f, MathX.Hex("#c4725f"), 0.25f);
            PaintCobalt = Lit("paint cobalt", null, WeaveNormal, MathX.Hex("#3c5c96"), 0.3f, 0f, MathX.Hex("#3c5c96"), 0.25f);
            PaintSun = Lit("paint sun", null, WeaveNormal, MathX.Hex("#d2a544"), 0.3f, 0f, MathX.Hex("#d2a544"), 0.25f);
            PaintCream = Lit("paint cream", null, WeaveNormal, MathX.Hex("#dbc9a7"), 0.3f, 0f, MathX.Hex("#dbc9a7"), 0.25f);
            TrimWhite = Lit("trim ivory", null, WeaveNormal, MathX.Hex("#e2d8c2"), 0.38f, 0f, MathX.Hex("#e2d8c2"), 0.22f);
            ToyModel = Lit("kenney toy color atlas", toyAtlas, null, Color.white, 0.48f, 0f, Color.white, 0f);
            TrainModel = Lit("kenney train color atlas", trainAtlas, null, Color.white, 0.42f, 0f, Color.white, 0f);

            VelvetRed = Lit("red velvet", velour, velourN, new Color(0.85f, 0.78f, 0.78f), 0.15f, 0f, MathX.Hex("#7a1f26"), 0.45f);
            VelvetGreen = Lit("green velvet", fabric, WeaveNormal, MathX.Hex("#3b6a52"), 0.15f, 0f, MathX.Hex("#2f5842"), 0.45f);
            VelvetBlue = Lit("blue velvet", fabric, WeaveNormal, MathX.Hex("#3a5580"), 0.15f, 0f, MathX.Hex("#2f4668"), 0.45f);
            VelvetCream = Lit("cream velvet", fabric, WeaveNormal, MathX.Hex("#b9a982"), 0.18f, 0f, MathX.Hex("#a99a74"), 0.45f);
            SetOcclusion(VelvetRed, "velour_velvet/ao", 0.72f);

            LeatherBrown = Lit("brown leather", leather, leatherN, MathX.Hex("#976640"), 0.35f, 0f, MathX.Hex("#754c2e"), 1f);
            LeatherGreen = Lit("green leather", leather, leatherN, MathX.Hex("#527a50"), 0.35f, 0f, MathX.Hex("#405e3e"), 1f);
            SetOcclusion(LeatherBrown, "brown_leather/ao", 0.72f);
            SetOcclusion(LeatherGreen, "brown_leather/ao", 0.72f);

            RugRed = Lit("burgundy rug", rugRedTex, WeaveNormal, Color.white, 0.12f, 0f, MathX.Hex("#5e1c22"), 0.35f);
            RugGreen = Lit("forest rug", rugGreenTex, WeaveNormal, Color.white, 0.12f, 0f, MathX.Hex("#1c3a2c"), 0.35f);
            RugBlue = Lit("navy rug", rugBlueTex, WeaveNormal, Color.white, 0.12f, 0f, MathX.Hex("#1b2d4a"), 0.35f);
            RugGold = Lit("antique gold rug", rugGoldTex, WeaveNormal, Color.white, 0.12f, 0f, MathX.Hex("#6b4a1f"), 0.35f);
            RugRunnerRed = Lit("crimson runner", rugRunnerRedTex, WeaveNormal, Color.white, 0.12f, 0f, MathX.Hex("#5e1c22"), 0.35f);
            RugRunnerBlue = Lit("sapphire runner", rugRunnerBlueTex, WeaveNormal, Color.white, 0.12f, 0f, MathX.Hex("#1b2d4a"), 0.35f);

            CeramicWhite = Lit("porcelain", null, WeaveNormal, MathX.Hex("#cfc9bc"), 0.42f, 0f, MathX.Hex("#c7bfae"), 0.1f);
            CeramicBlue = Lit("blue porcelain", null, WeaveNormal, MathX.Hex("#34507e"), 0.42f, 0f, MathX.Hex("#2b4570"), 0.1f);
            Glass = Lit("glass", null, null, new Color(0.75f, 0.85f, 1f, 0.28f), 0.95f, 0f, new Color(0.6f, 0.75f, 0.9f, 0.3f), 1f);
            MakeTransparent(Glass, 0.22f);
            WindowGlass = Unlit("window glass", new Color(0.58f, 0.72f, 0.88f, 0.1f));
            MakeTransparent(WindowGlass, 0.1f);
            WindowGlass.SetFloat("_ZWrite", 0f);
            WindowGlass.renderQueue = 3000;
            Mirror = Lit("mirror", mirrorTex, null, Color.white, 0.9f, 0.3f, MathX.Hex("#9aa8b2"), 1f);
            Paper = Lit("paper", null, WeaveNormal, MathX.Hex("#D8C8A6"), 0.1f, 0f, MathX.Hex("#CFBE9B"), 0.3f);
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

            BookRed = Lit("book oxblood", null, WeaveNormal, MathX.Hex("#6e2a2e"), 0.5f, 0f, MathX.Hex("#6e2a2e"), 0.3f);
            BookGreen = Lit("book forest", null, WeaveNormal, MathX.Hex("#2f5640"), 0.5f, 0f, MathX.Hex("#2f5640"), 0.3f);
            BookBlue = Lit("book indigo", null, WeaveNormal, MathX.Hex("#2b3f66"), 0.5f, 0f, MathX.Hex("#2b3f66"), 0.3f);
            BookGold = Lit("book gilt", null, WeaveNormal, MathX.Hex("#8f7231"), 0.6f, 0.2f, MathX.Hex("#8f7231"), 0.3f);
            BookBrown = Lit("book leather", null, WeaveNormal, MathX.Hex("#58392a"), 0.5f, 0f, MathX.Hex("#58392a"), 0.3f);
            BookCream = Lit("book vellum", null, WeaveNormal, MathX.Hex("#b5aa8c"), 0.45f, 0f, MathX.Hex("#b5aa8c"), 0.3f);
            BookNavy = Lit("book charcoal", null, WeaveNormal, MathX.Hex("#2a2d36"), 0.5f, 0f, MathX.Hex("#2a2d36"), 0.3f);
            BookOchre = Lit("book umber", null, WeaveNormal, MathX.Hex("#7c5a2e"), 0.55f, 0f, MathX.Hex("#7c5a2e"), 0.3f);

            Paintings = new Material[8];
            for (int i = 0; i < 8; i++) Paintings[i] = Lit("portrait " + i, portraits[i], null, Color.white, 0.32f, 0f, new Color(0.3f, 0.22f, 0.15f), 1f);

            // Toy paints: rich storybook enamel colours that read as painted wood and tin.
            Color[] balloonColors =
            {
                MathX.Hex("#C63F32"), MathX.Hex("#3E8C5A"), MathX.Hex("#E0A63A"), MathX.Hex("#3F72B8"),
                MathX.Hex("#8B5A8E"), MathX.Hex("#D97A3A"), MathX.Hex("#6F9A5A"), MathX.Hex("#4E5A9E"),
                MathX.Hex("#2F8B86"), MathX.Hex("#D9788A"), MathX.Hex("#F1E3C6")
            };
            Balloons = new Material[balloonColors.Length];
            for (int i = 0; i < balloonColors.Length; i++)
                Balloons[i] = Lit("toy paint " + i, fabric, WeaveNormal, balloonColors[i], 0.46f, 0f, balloonColors[i], 0.28f);

            Color[] buntingColors =
            {
                MathX.Hex("#C4473A"), MathX.Hex("#E0A63A"), MathX.Hex("#2F7F7A"), MathX.Hex("#3E6DA8"), MathX.Hex("#F3E6CC")
            };
            Bunting = new Material[buntingColors.Length];
            for (int i = 0; i < buntingColors.Length; i++)
                Bunting[i] = Lit("bunting " + i, fabric, WeaveNormal, buntingColors[i], 0.2f, 0f, buntingColors[i], 0.3f);

            Color[] curtainColors =
            {
                MathX.Hex("#5a1f28"), MathX.Hex("#2b4636"), MathX.Hex("#1f2d4a"), MathX.Hex("#6a5130")
            };
            Curtains = new Material[curtainColors.Length];
            for (int i = 0; i < curtainColors.Length; i++)
                Curtains[i] = Lit("curtain " + i, fabric, WeaveNormal, curtainColors[i], 0.12f, 0f, curtainColors[i], 0.5f);

            // ---- Toymaker's Workshop painted storybook set
            Texture2D quiltStar = Asset("quilt_star", false);
            Texture2D quiltWarm = Asset("quilt_warm", false);
            Texture2D quiltBlue = Asset("quilt_blue", false);
            Texture2D quiltGreen = Asset("quilt_green", false);
            Texture2D wainscot = Asset("wainscot_teal", true);
            Texture2D wainscotN = Asset("wainscot_teal_normal", true);
            Texture2D ceilingPlanks = Asset("ceiling_planks", true);
            Texture2D ceilingPlanksN = Asset("ceiling_planks_normal", true);
            Texture2D wallpaperToys = Asset("wallpaper_toys", true);
            Texture2D wrapStripes = Asset("giftwrap_stripes", true);
            Texture2D wrapDots = Asset("giftwrap_dots", true);
            Texture2D wrapStars = Asset("giftwrap_stars", true);
            Texture2D ginghamRed = Asset("fabric_gingham_red", true);
            Texture2D ginghamTeal = Asset("fabric_gingham_teal", true);
            Texture2D blueprintHorse = Asset("blueprint_horse", false);
            Texture2D blueprintBear = Asset("blueprint_bear", false);
            Texture2D blueprintTrain = Asset("blueprint_train", false);
            Texture2D blueprintPuppet = Asset("blueprint_puppet", false);
            Texture2D backdrop = Asset("puppet_backdrop", false);
            Texture2D signWorkshop = Asset("sign_workshop", false);
            Texture2D signTheatre = Asset("sign_theatre", false);
            Texture2D signPaint = Asset("sign_paint", false);
            Texture2D signTrains = Asset("sign_trains", false);
            Texture2D signPuppets = Asset("sign_puppets", false);
            Texture2D signPacking = Asset("sign_packing", false);
            Texture2D signWorkbenches = Asset("sign_workbenches", false);
            Texture2D splats = Asset("paint_splats", false);
            Texture2D lanternPaper = Asset("lantern_paper", true);

            QuiltStar = Lit("star quilt", quiltStar, WeaveNormal, Color.white, 0.1f, 0f, MathX.Hex("#EADFC8"), 0.35f);
            QuiltWarm = Lit("pinwheel quilt", quiltWarm, WeaveNormal, Color.white, 0.1f, 0f, MathX.Hex("#EADFC8"), 0.35f);
            QuiltBlue = Lit("blue star quilt", quiltBlue, WeaveNormal, Color.white, 0.1f, 0f, MathX.Hex("#EADFC8"), 0.35f);
            QuiltGreen = Lit("green pinwheel quilt", quiltGreen, WeaveNormal, Color.white, 0.1f, 0f, MathX.Hex("#EADFC8"), 0.35f);
            WainscotTeal = Lit("teal beadboard", wainscot, wainscotN, Color.white, 0.42f, 0f, MathX.Hex("#2F6461"), 0.9f);
            CeilingPlanks = Lit("cream ceiling planks", ceilingPlanks, ceilingPlanksN, Color.white, 0.08f, 0f, MathX.Hex("#E9DBC0"), 0.8f);
            WallpaperToys = Lit("toy stencil wallpaper", wallpaperToys, plasterNormal, Color.white, 0.1f, 0f, MathX.Hex("#EADCC1"), 0.35f);
            GiftWrapStripes = Lit("striped wrapping paper", wrapStripes, WeaveNormal, Color.white, 0.28f, 0f, MathX.Hex("#C4473A"), 0.3f);
            GiftWrapDots = Lit("dotted wrapping paper", wrapDots, WeaveNormal, Color.white, 0.28f, 0f, MathX.Hex("#2F6E6A"), 0.3f);
            GiftWrapStars = Lit("starry wrapping paper", wrapStars, WeaveNormal, Color.white, 0.28f, 0f, MathX.Hex("#2F4F80"), 0.3f);
            GinghamRed = Lit("red gingham", ginghamRed, WeaveNormal, Color.white, 0.12f, 0f, MathX.Hex("#C4473A"), 0.35f);
            GinghamTeal = Lit("teal gingham", ginghamTeal, WeaveNormal, Color.white, 0.12f, 0f, MathX.Hex("#2F6E6A"), 0.35f);
            BlueprintHorse = Lit("rocking horse blueprint", blueprintHorse, null, Color.white, 0.12f, 0f, MathX.Hex("#EADDC0"), 0f);
            BlueprintBear = Lit("teddy blueprint", blueprintBear, null, Color.white, 0.12f, 0f, MathX.Hex("#EADDC0"), 0f);
            BlueprintTrain = Lit("engine blueprint", blueprintTrain, null, Color.white, 0.12f, 0f, MathX.Hex("#EADDC0"), 0f);
            BlueprintPuppet = Lit("marionette blueprint", blueprintPuppet, null, Color.white, 0.12f, 0f, MathX.Hex("#EADDC0"), 0f);
            PuppetBackdrop = Lit("puppet stage backdrop", backdrop, null, Color.white, 0.12f, 0f, MathX.Hex("#3A3055"), 0f);
            Emissive(PuppetBackdrop, new Color(0.34f, 0.27f, 0.33f));
            SignWorkshop = Lit("workshop sign", signWorkshop, null, Color.white, 0.18f, 0f, MathX.Hex("#264E4C"), 0f);
            SignTheatre = Lit("toy theatre sign", signTheatre, null, Color.white, 0.18f, 0f, MathX.Hex("#5E1F26"), 0f);
            SignPaint = Lit("paint room sign", signPaint, null, Color.white, 0.18f, 0f, MathX.Hex("#2F6461"), 0f);
            SignTrains = Lit("train hall sign", signTrains, null, Color.white, 0.18f, 0f, MathX.Hex("#2F4F80"), 0f);
            SignPuppets = Lit("puppet room sign", signPuppets, null, Color.white, 0.18f, 0f, MathX.Hex("#7C4E75"), 0f);
            SignPacking = Lit("packing room sign", signPacking, null, Color.white, 0.18f, 0f, MathX.Hex("#8C5A3C"), 0f);
            SignWorkbenches = Lit("workbenches sign", signWorkbenches, null, Color.white, 0.18f, 0f, MathX.Hex("#2F6461"), 0f);
            Emissive(SignWorkshop, new Color(0.2f, 0.17f, 0.12f));
            Emissive(SignTheatre, new Color(0.22f, 0.15f, 0.11f));
            Emissive(SignPaint, new Color(0.16f, 0.14f, 0.1f));
            Emissive(SignTrains, new Color(0.14f, 0.13f, 0.11f));
            Emissive(SignPuppets, new Color(0.16f, 0.13f, 0.13f));
            Emissive(SignPacking, new Color(0.17f, 0.13f, 0.1f));
            Emissive(SignWorkbenches, new Color(0.16f, 0.14f, 0.1f));
            PaintSplats = UnlitTransparent("paint splats", Color.white, splats);
            PaintSplats.SetFloat("_Cull", 0f);
            Texture2D easelPainting = Asset("easel_painting", false);
            Texture2D sunPatch = Asset("sun_patch", false);
            EaselPainting = Lit("easel painting", easelPainting, null, Color.white, 0.18f, 0f, MathX.Hex("#8FC8EA"), 0f);
            Emissive(EaselPainting, new Color(0.12f, 0.1f, 0.08f));
            SunPatch = UnlitTransparent("sun patch", new Color(1f, 0.86f, 0.6f, 0.4f), sunPatch);
            SunPatch.SetFloat("_Cull", 0f);
            Texture2D shaftTex = LoadGenerated("shaft", () => CreateShaft(), false);
            SunShaft = ShaftMaterial("sun shaft", new Color(1f, 0.86f, 0.62f, 0.3f), shaftTex);
            SkylightShaft = ShaftMaterial("skylight shaft", new Color(1f, 0.9f, 0.72f, 0.08f), shaftTex);
            LanternPaper = Lit("lantern paper", lanternPaper, WeaveNormal, Color.white, 0.08f, 0f, MathX.Hex("#F6E3B4"), 0.25f);
            Emissive(LanternPaper, new Color(0.72f, 0.46f, 0.2f));
            WarmBulb = Unlit("warm bulb", new Color(1f, 0.78f, 0.46f) * 4.0f);
            FairyLight = Unlit("fairy light", new Color(1f, 0.7f, 0.36f) * 4.6f);
            FurBrown = Lit("teddy fur", fabric, WeaveNormal, MathX.Hex("#B47C4C"), 0.06f, 0f, MathX.Hex("#B47C4C"), 0.3f);
            FurCream = Lit("cream fur", fabric, WeaveNormal, MathX.Hex("#EDD9B6"), 0.06f, 0f, MathX.Hex("#EDD9B6"), 0.3f);
            ToyRed = Balloons[0];
            ToyMustard = Balloons[2];
            ToyCobalt = Balloons[3];
            ToyPlum = Balloons[4];
            ToyOrange = Balloons[5];
            ToySage = Balloons[6];
            ToyTeal = Balloons[8];
            ToyRose = Balloons[9];
            ToyCream = Balloons[10];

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
                WoodDark, WoodPanel, WoodWalnut, WoodOak, WoodOakLight, WoodToyFloor, WoodPlywood, WoodFloor, WoodBlack, Brass, Gold, Iron, Silver, ChandelierGold, Crystal,
                MarbleCream, MarbleDark, MarbleChecker, MarbleInlay, MarbleGreen, CheckerMint, CheckerGallery, StoneCellar, KitchenFloor,
                WallpaperGold, WallpaperGreen, WallpaperBlue, WallpaperRed, WallpaperTeal,
                PlasterCream, PlasterWarm, CeilingCream, PlasterToy, ToyPaintSage, FoyerPlaster, GalleryPlaster, PantryPlaster, KitchenPlaster, VelvetRed, VelvetGreen, VelvetBlue, VelvetCream,
                LeatherBrown, LeatherGreen, RugRed, RugGreen, RugBlue, RugGold, RugRunnerRed, RugRunnerBlue, CeramicWhite, CeramicBlue, Glass, WindowGlass, Mirror,
                Paper, WhiteStatue, BlackFabric, Sheer, NightSky, DaySky, ToyModel, TrainModel, Flame, Ember, Candle, LanternGlow, MuzzleGlow, Dust, Shaft
            });
            All.AddRange(new[] { BookRed, BookGreen, BookBlue, BookGold, BookBrown, BookCream, BookNavy, BookOchre });
            All.AddRange(new[] { PaintAqua, PaintEmerald, PaintViolet, PaintCoral, PaintCobalt, PaintSun, PaintCream, TrimWhite });
            All.AddRange(Paintings);
            All.AddRange(Balloons);
            All.AddRange(Bunting);
            All.AddRange(Curtains);
            All.AddRange(new[]
            {
                QuiltStar, QuiltWarm, QuiltBlue, QuiltGreen, WainscotTeal, CeilingPlanks, WallpaperToys, WoodBeam,
                GiftWrapStripes, GiftWrapDots, GiftWrapStars, GinghamRed, GinghamTeal,
                BlueprintHorse, BlueprintBear, BlueprintTrain, BlueprintPuppet, PuppetBackdrop,
                SignWorkshop, SignTheatre, SignPaint, SignTrains, SignPuppets, SignPacking, SignWorkbenches,
                PaintSplats, EaselPainting, SunPatch, SunShaft, SkylightShaft, LanternPaper, WarmBulb, FairyLight, FurBrown, FurCream
            });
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

        private Texture2D Asset(string name, bool repeat = true)
        {
            Texture2D tex = Resources.Load<Texture2D>("Generated/" + name);
            if (tex == null)
            {
                Debug.LogWarning("Missing generated texture: " + name);
                tex = Texture2D.whiteTexture;
            }
            tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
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

        private void Emissive(Material material, Color color)
        {
            if (material == null) return;
            material.SetColor("_EmissionColor", color);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }

        private Material Unlit(string name, Color color)
        {
            Material m = new Material(unlitShader) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetColor("_Color", color);
            BaseColors[m] = new Color(Mathf.Clamp01(color.r), Mathf.Clamp01(color.g), Mathf.Clamp01(color.b), 1f);
            return m;
        }

        private Material ShaftMaterial(string name, Color color, Texture2D texture)
        {
            Material m = new Material(Shaders.Shaft) { name = name };
            m.SetColor("_BaseColor", color);
            m.SetTexture("_BaseMap", texture);
            m.renderQueue = 3000;
            BaseColors[m] = color;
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

        private static float SmoothEdge(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private Texture2D CreateShaft()
        {
            PixelCanvas c = new PixelCanvas(128, 256, new Color(0, 0, 0, 0));
            for (int y = 0; y < 256; y++)
            for (int x = 0; x < 128; x++)
            {
                float u = x / 128f;
                float v = y / 256f;
                float edge = SmoothEdge(u / 0.24f) * SmoothEdge((1f - u) / 0.24f);
                float fade = SmoothEdge(v / 0.18f) * SmoothEdge((1f - v) / 0.42f);
                c.Set(x, y, new Color(1f, 1f, 1f, edge * fade * 0.85f));
            }
            return c.ToTexture("shaft", false);
        }
    }
}
