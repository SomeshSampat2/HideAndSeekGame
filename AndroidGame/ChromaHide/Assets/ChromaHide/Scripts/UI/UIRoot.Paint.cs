using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    public partial class UIRoot
    {
        private class SwatchView
        {
            public RectTransform Rect;
            public Color Color;
            public Image Fill;
            public Image Outline;
            public GameObject Selected;
            public GameObject Check;
        }

        private class BrushChip
        {
            public float Size;
            public CandyButton Candy;
            public Image Dot;
            public Text Label;
        }

        private static readonly string[] PaletteHex =
        {
            "#FFFFFF", "#F1E9DC", "#C9C2B8", "#7A7580", "#1F1B24",
            "#FFD6E0", "#FF8FAB", "#FF4D6D", "#C9184A", "#7B1235",
            "#FFF1A8", "#FFD23F", "#FF9F1C", "#E2631B", "#8C3B12",
            "#CFF7D3", "#6EE7A0", "#22B573", "#128C7E", "#0B4F4A",
            "#CDE9FF", "#63B3FF", "#2F6BFF", "#7C4DFF", "#3B1F8F"
        };

        private static readonly string[] StarterRecent = { "#FF8FAB", "#FFD23F", "#6EE7A0", "#63B3FF", "#C9B6FF", "#F1E9DC" };

        private static readonly KeyValuePair<string, string>[] ColorNames =
        {
            new KeyValuePair<string, string>("Snow", "#FFFFFF"), new KeyValuePair<string, string>("Cream", "#F1E9DC"),
            new KeyValuePair<string, string>("Stone", "#C9C2B8"), new KeyValuePair<string, string>("Slate", "#7A7580"),
            new KeyValuePair<string, string>("Midnight", "#1F1B24"), new KeyValuePair<string, string>("Blush", "#FFD6E0"),
            new KeyValuePair<string, string>("Bubblegum", "#FF8FAB"), new KeyValuePair<string, string>("Cherry", "#FF4D6D"),
            new KeyValuePair<string, string>("Ruby", "#C9184A"), new KeyValuePair<string, string>("Wine", "#7B1235"),
            new KeyValuePair<string, string>("Butter", "#FFF1A8"), new KeyValuePair<string, string>("Sunshine", "#FFD23F"),
            new KeyValuePair<string, string>("Tangerine", "#FF9F1C"), new KeyValuePair<string, string>("Pumpkin", "#E2631B"),
            new KeyValuePair<string, string>("Cocoa", "#8C3B12"), new KeyValuePair<string, string>("Mint", "#CFF7D3"),
            new KeyValuePair<string, string>("Seafoam", "#6EE7A0"), new KeyValuePair<string, string>("Emerald", "#22B573"),
            new KeyValuePair<string, string>("Teal", "#128C7E"), new KeyValuePair<string, string>("Forest", "#0B4F4A"),
            new KeyValuePair<string, string>("Ice", "#CDE9FF"), new KeyValuePair<string, string>("Sky", "#63B3FF"),
            new KeyValuePair<string, string>("Cobalt", "#2F6BFF"), new KeyValuePair<string, string>("Violet", "#7C4DFF"),
            new KeyValuePair<string, string>("Grape", "#3B1F8F"), new KeyValuePair<string, string>("Lavender", "#C9B6FF"),
            new KeyValuePair<string, string>("Lilac", "#E3B8FF"), new KeyValuePair<string, string>("Peach", "#FFC9A8"),
            new KeyValuePair<string, string>("Sand", "#E8D3A6"), new KeyValuePair<string, string>("Olive", "#8A9A3B"),
            new KeyValuePair<string, string>("Coral", "#FF7F6B"), new KeyValuePair<string, string>("Aqua", "#19D3C5"),
            new KeyValuePair<string, string>("Navy", "#1D2B6B"), new KeyValuePair<string, string>("Plum", "#6B2D6B"),
            new KeyValuePair<string, string>("Walnut", "#5C3A21"), new KeyValuePair<string, string>("Terracotta", "#C4684A"),
            new KeyValuePair<string, string>("Sage", "#A3B899"), new KeyValuePair<string, string>("Rose", "#E8607C"),
            new KeyValuePair<string, string>("Lemon", "#F7E65A"), new KeyValuePair<string, string>("Lime", "#B6F23B")
        };

        private static readonly float[] BrushSizes = { 0.01f, 0.025f, 0.05f, 0.1f, 0.2f, 0.3f };
        private static readonly string[] BrushLabels = { "1", "2.5", "5", "10", "20", "30" };

        private ColorPicker picker;
        private UISegmented paintTabs;
        private GameObject swatchPage;
        private GameObject mixerPage;
        private Slider sizeSlider;
        private Slider opacitySlider;
        private Slider roughnessSlider;
        private Slider metalnessSlider;
        private Text paintHex;
        private Text paintName;
        private Text paintTime;
        private Text sizeValue;
        private Text opacityValue;
        private CandyButton paintPhasePlate;
        private Image paintSwatch;
        private Image brushPreviewDot;
        private Image brushPreviewRing;
        private RectTransform brushPreviewHost;
        private GameObject eyedropperButton;
        private CandyButton eyedropperCandy;
        private GameObject eyedropperBanner;
        private CandyButton resetCandy;
        private readonly List<SwatchView> paletteSwatches = new List<SwatchView>();
        private readonly List<SwatchView> recentSwatches = new List<SwatchView>();
        private readonly List<Color> recentColors = new List<Color>();
        private readonly List<BrushChip> brushChips = new List<BrushChip>();
        private Color currentPaint = MathX.Hex("#63B3FF");
        private float currentBrush = 0.05f;
        private float recentCommitAt = -1f;
        private bool resetArmed;
        private float resetArmUntil;

        private void BuildPaint()
        {
            paintScreen = MakeScreen("Paint Studio");

            Image topScrim = UITheme.NewImage("top scrim", paintScreen.transform, UISprites.Fade(UIFade.Down), UITheme.WithAlpha(UITheme.Night, 0.55f));
            UITheme.Place(topScrim.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 230f));
            topScrim.type = Image.Type.Simple;

            BuildPaintTopBar();
            BuildColorDock();
            BuildBrushDock();

            RectTransform hint = UITheme.NewGlass("hint", paintScreen.transform, new Vector2(780f, 76f), 38f, 0.8f);
            UITheme.At(hint, TextAnchor.LowerCenter, 0f, 26f, 780f, 76f);
            Text hintText = UITheme.Heading("text", hint, "DRAG ON THE BODY TO PAINT  ·  DRAG ELSEWHERE TO ORBIT", 25, Color.white, MathX.Hex("#1A0D55"), TextAnchor.MiddleCenter, 3f, false);
            UITheme.Stretch(hintText.rectTransform, 16f, 16f, 0f, 2f);
            PopIn(hint, 0.5f, new Vector2(0f, -40f), 0.5f, 0.85f);

            RectTransform banner = UITheme.NewPlate("eyedropper banner", paintScreen.transform, "TAP THE ROOM TO COPY A COLOUR", 32, new Vector2(680f, 80f), UITheme.Teal, UIIcon.Dropper);
            UITheme.At(banner, TextAnchor.UpperCenter, 0f, 206f, 680f, 80f);
            eyedropperBanner = banner.gameObject;
            UIIdle bannerIdle = banner.gameObject.AddComponent<UIIdle>();
            bannerIdle.ScaleAmount = 0.02f;
            bannerIdle.Speed = 0.9f;
            bannerIdle.Rebase();
            eyedropperBanner.SetActive(false);

            SeedRecent();
            SetBrushSize(0.05f);
            SetPaintColor(currentPaint);
            paintScreen.SetActive(false);
        }

        private void BuildPaintTopBar()
        {
            RectTransform title = UITheme.NewPlate("title", paintScreen.transform, "PAINT STUDIO", 46, new Vector2(430f, 90f), UITheme.Purple, UIIcon.Brush);
            UITheme.At(title, TextAnchor.UpperLeft, 28f, 22f, 430f, 90f);
            PopIn(title, 0f, new Vector2(-80f, 0f), 0.5f, 0.85f);

            RectTransform phase = UITheme.NewPlate("phase", paintScreen.transform, "PREPARATION", 30, new Vector2(320f, 62f), UITheme.Teal);
            UITheme.At(phase, TextAnchor.UpperCenter, 0f, 130f, 320f, 62f);
            paintPhasePlate = phase.GetComponent<CandyButton>();
            PopIn(phase, 0.08f, new Vector2(0f, 40f), 0.5f, 0.85f);

            RectTransform timer = UITheme.NewGlass("timer", paintScreen.transform, new Vector2(250f, 96f), 48f, 0.9f);
            UITheme.At(timer, TextAnchor.UpperCenter, 0f, 22f, 250f, 96f);
            paintTime = UITheme.Heading("time", timer, "1:30", 68, Color.white, MathX.Hex("#1A0D55"));
            UITheme.Stretch(paintTime.rectTransform, 0f, 0f, 0f, 6f);
            PopIn(timer, 0.04f, new Vector2(0f, 60f), 0.5f, 0.85f);

            RectTransform doneWrap = Wrap("done wrap", paintScreen.transform, TextAnchor.UpperRight, 28f, 20f, 290f, 108f);
            PopIn(doneWrap, 0.1f, new Vector2(80f, 0f), 0.5f, 0.85f);
            Button done = UITheme.NewCandyButton("done", doneWrap, "DONE", 52, new Vector2(290f, 98f), UITheme.Green, UIIcon.Check, -1f, true, true);
            Fit(done);
            done.onClick.AddListener(() => OnPaintDone?.Invoke());
        }

        private void BuildColorDock()
        {
            RectTransform wrap = Wrap("palette wrap", paintScreen.transform, TextAnchor.UpperLeft, 24f, 138f, 480f, 920f);
            PopIn(wrap, 0.05f, new Vector2(-120f, 0f), 0.55f, 0.92f);
            RectTransform card = UITheme.NewCard("palette", wrap, new Vector2(480f, 920f), 46f);
            UITheme.Stretch(card);

            Text header = UITheme.Heading("title", card, "COLOUR", 44, UITheme.Ink, Color.clear, TextAnchor.MiddleLeft, 0f, false);
            UITheme.At(header.rectTransform, TextAnchor.UpperLeft, 32f, 18f, 300f, 52f);
            Image dot = UITheme.NewImage("accent", card, UISprites.Circle(), UITheme.Bubblegum);
            UITheme.At(dot.rectTransform, TextAnchor.UpperRight, 34f, 30f, 26f, 26f);
            Image dot2 = UITheme.NewImage("accent", card, UISprites.Circle(), UITheme.Sun);
            UITheme.At(dot2.rectTransform, TextAnchor.UpperRight, 66f, 30f, 26f, 26f);
            Image dot3 = UITheme.NewImage("accent", card, UISprites.Circle(), UITheme.Aqua);
            UITheme.At(dot3.rectTransform, TextAnchor.UpperRight, 98f, 30f, 26f, 26f);

            RectTransform previewRow = UITheme.NewRect("preview", card);
            UITheme.At(previewRow, TextAnchor.UpperLeft, 28f, 78f, 424f, 96f);
            Image previewShadow = UITheme.NewSoftShadow("shadow", previewRow, 26f, 10f, 0.25f, new Vector2(0f, -5f));
            previewShadow.rectTransform.anchorMax = new Vector2(0f, 1f);
            previewShadow.rectTransform.offsetMax = new Vector2(124f + 10f, 10f);
            Image previewEdge = UITheme.NewRounded("edge", previewRow, 28f, UITheme.Plum);
            UITheme.At(previewEdge.rectTransform, TextAnchor.MiddleLeft, 0f, 0f, 124f, 96f);
            paintSwatch = UITheme.NewRounded("swatch", previewRow, 22f, Color.white);
            UITheme.At(paintSwatch.rectTransform, TextAnchor.MiddleLeft, 6f, 0f, 112f, 84f);
            Image previewGloss = UITheme.NewRounded("gloss", paintSwatch.transform, 14f, Color.white);
            previewGloss.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            previewGloss.rectTransform.anchorMax = new Vector2(1f, 1f);
            previewGloss.rectTransform.offsetMin = new Vector2(10f, 0f);
            previewGloss.rectTransform.offsetMax = new Vector2(-10f, -6f);
            previewGloss.gameObject.AddComponent<UIGradient>().Set(new Color(1f, 1f, 1f, 0.4f), new Color(1f, 1f, 1f, 0f));
            paintHex = UITheme.Heading("hex", previewRow, "#63B3FF", 52, UITheme.Ink, Color.clear, TextAnchor.MiddleLeft, 0f, false);
            UITheme.At(paintHex.rectTransform, TextAnchor.UpperLeft, 144f, 6f, 280f, 58f);
            paintName = UITheme.Caption("name", previewRow, "Sky", 28, UITheme.InkSoft, TextAnchor.MiddleLeft);
            UITheme.At(paintName.rectTransform, TextAnchor.UpperLeft, 146f, 60f, 280f, 34f);

            paintTabs = UISegmented.Create("tabs", card, new Vector2(424f, 76f), new[] { "SWATCHES", "MIXER" }, UITheme.Purple, 29);
            UITheme.At((RectTransform)paintTabs.transform, TextAnchor.UpperLeft, 28f, 190f, 424f, 76f);
            paintTabs.Changed = index =>
            {
                swatchPage.SetActive(index == 0);
                mixerPage.SetActive(index == 1);
            };

            RectTransform swatches = UITheme.NewRect("swatch page", card);
            UITheme.At(swatches, TextAnchor.UpperLeft, 28f, 280f, 424f, 406f);
            swatchPage = swatches.gameObject;
            for (int i = 0; i < PaletteHex.Length; i++)
            {
                SwatchView swatch = NewSwatch(swatches, MathX.Hex(PaletteHex[i]), 74f);
                UITheme.At(swatch.Rect, TextAnchor.UpperLeft, 9f + (i % 5) * 83f, (i / 5) * 83f, 74f, 74f);
                SwatchView captured = swatch;
                swatch.Rect.GetComponent<Button>().onClick.AddListener(() => PickSwatch(captured));
                paletteSwatches.Add(swatch);
            }

            RectTransform mixer = UITheme.NewRect("mixer page", card);
            UITheme.At(mixer, TextAnchor.UpperLeft, 28f, 280f, 424f, 406f);
            mixerPage = mixer.gameObject;
            picker = ColorPicker.Create("picker", mixer, new Vector2(424f, 406f));
            UITheme.Stretch((RectTransform)picker.transform);
            picker.Changed = color => ApplyPickedColor(color);
            mixerPage.SetActive(false);

            Text recentLabel = UITheme.Caption("recent label", card, "RECENT", 24, UITheme.InkSoft, TextAnchor.MiddleLeft);
            UITheme.At(recentLabel.rectTransform, TextAnchor.UpperLeft, 32f, 694f, 200f, 28f);
            for (int i = 0; i < 6; i++)
            {
                SwatchView swatch = NewSwatch(card, Color.white, 52f);
                UITheme.At(swatch.Rect, TextAnchor.UpperLeft, 32f + i * 70f, 728f, 52f, 52f);
                SwatchView captured = swatch;
                swatch.Rect.GetComponent<Button>().onClick.AddListener(() => PickSwatch(captured));
                recentSwatches.Add(swatch);
            }

            Button dropper = UITheme.NewCandyButton("eyedropper", card, "PICK FROM ROOM", 38, new Vector2(424f, 92f), UITheme.Teal, UIIcon.Dropper, -1f, false, true);
            UITheme.At(dropper.GetComponent<RectTransform>(), TextAnchor.LowerLeft, 28f, 34f, 424f, 92f);
            dropper.onClick.AddListener(ToggleEyedropper);
            eyedropperButton = dropper.gameObject;
            eyedropperCandy = dropper.GetComponent<CandyButton>();
        }

        private void BuildBrushDock()
        {
            RectTransform wrap = Wrap("brush wrap", paintScreen.transform, TextAnchor.UpperRight, 24f, 138f, 480f, 920f);
            PopIn(wrap, 0.1f, new Vector2(120f, 0f), 0.55f, 0.92f);
            RectTransform card = UITheme.NewCard("brush", wrap, new Vector2(480f, 920f), 46f);
            UITheme.Stretch(card);

            Text header = UITheme.Heading("title", card, "BRUSH", 44, UITheme.Ink, Color.clear, TextAnchor.MiddleLeft, 0f, false);
            UITheme.At(header.rectTransform, TextAnchor.UpperLeft, 32f, 18f, 300f, 52f);
            Image brushIcon = UITheme.NewImage("icon", card, UISprites.Icon(UIIcon.Brush), UITheme.Bubblegum);
            UITheme.At(brushIcon.rectTransform, TextAnchor.UpperRight, 32f, 22f, 52f, 52f);

            for (int i = 0; i < BrushSizes.Length; i++)
            {
                BrushChip chip = NewBrushChip(card, BrushSizes[i], BrushLabels[i]);
                UITheme.At(chip.Candy.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 28f + (i % 3) * 145f, 80f + (i / 3) * 128f, 134f, 118f);
                brushChips.Add(chip);
            }

            Text sizeLabel = UITheme.Caption("size label", card, "SIZE", 24, UITheme.InkSoft, TextAnchor.MiddleLeft);
            UITheme.At(sizeLabel.rectTransform, TextAnchor.UpperLeft, 32f, 342f, 200f, 30f);
            sizeValue = UITheme.Heading("size value", card, "5 cm", 34, UITheme.Ink, Color.clear, TextAnchor.MiddleRight, 0f, false);
            UITheme.At(sizeValue.rectTransform, TextAnchor.UpperRight, 32f, 336f, 220f, 40f);
            sizeSlider = UITheme.NewSlider("size", card, new Vector2(424f, 62f), UITheme.Purple);
            UITheme.At(sizeSlider.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 28f, 376f, 424f, 62f);
            sizeSlider.onValueChanged.AddListener(t =>
            {
                float size = SliderToSize(t);
                OnBrushSize?.Invoke(size);
                SetBrushSize(size, true);
            });

            RectTransform well = UITheme.NewRect("preview well", card);
            UITheme.At(well, TextAnchor.UpperLeft, 28f, 452f, 424f, 104f);
            Image wellBack = UITheme.NewRoundedGradient("back", well, 28f, MathX.Hex("#D3C6F7"), MathX.Hex("#EAE3FF"));
            UITheme.Stretch(wellBack.rectTransform);
            Image checker = UITheme.NewImage("checker", well, UISprites.Checker(), new Color(0.62f, 0.55f, 0.9f, 0.38f));
            checker.type = Image.Type.Tiled;
            UITheme.Stretch(checker.rectTransform, 14f, 14f, 14f, 14f);
            checker.pixelsPerUnitMultiplier = 2.2f;
            Image wellRim = UITheme.NewImage("rim", well, UISprites.RoundedOutline(28f, 3f), new Color(1f, 1f, 1f, 0.85f));
            wellRim.type = Image.Type.Sliced;
            UITheme.Stretch(wellRim.rectTransform);
            brushPreviewHost = UITheme.NewRect("dot host", well);
            UITheme.At(brushPreviewHost, TextAnchor.MiddleCenter, 0f, 0f, 104f, 104f);
            brushPreviewDot = UITheme.NewImage("dot", brushPreviewHost, UISprites.BrushDot(), Color.white);
            UITheme.Stretch(brushPreviewDot.rectTransform);
            brushPreviewRing = UITheme.NewImage("ring", brushPreviewHost, UISprites.Ring(3f), new Color(0.17f, 0.1f, 0.42f, 0.55f));
            UITheme.Stretch(brushPreviewRing.rectTransform);

            Text opacityLabel = UITheme.Caption("opacity label", card, "OPACITY", 24, UITheme.InkSoft, TextAnchor.MiddleLeft);
            UITheme.At(opacityLabel.rectTransform, TextAnchor.UpperLeft, 32f, 576f, 200f, 30f);
            opacityValue = UITheme.Heading("opacity value", card, "55%", 34, UITheme.Ink, Color.clear, TextAnchor.MiddleRight, 0f, false);
            UITheme.At(opacityValue.rectTransform, TextAnchor.UpperRight, 32f, 570f, 220f, 40f);
            opacitySlider = UITheme.NewSlider("opacity", card, new Vector2(424f, 62f), UITheme.Orange);
            UITheme.At(opacitySlider.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 28f, 610f, 424f, 62f);
            opacitySlider.SetValueWithoutNotify(0.55f);
            opacitySlider.onValueChanged.AddListener(v =>
            {
                OnPaintOpacity?.Invoke(v);
                UpdateBrushPreview();
            });

            Button turn = UITheme.NewCandyButton("turn", card, "TURN AROUND", 36, new Vector2(424f, 88f), UITheme.Blue, UIIcon.Spin, -1f, false, true);
            UITheme.At(turn.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 28f, 700f, 424f, 88f);
            turn.onClick.AddListener(() => OnPaintTurn?.Invoke());

            Button reset = UITheme.NewCandyButton("reset", card, "RESET BODY", 36, new Vector2(424f, 88f), UITheme.Red, UIIcon.Trash, -1f, false, false);
            UITheme.At(reset.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 28f, 806f, 424f, 88f);
            reset.onClick.AddListener(OnResetPressed);
            resetCandy = reset.GetComponent<CandyButton>();
        }

        private BrushChip NewBrushChip(Transform parent, float size, string label)
        {
            Button button = UITheme.NewCandyButton("size " + label, parent, null, 0, new Vector2(134f, 118f), UITheme.Glass, null, 8f);
            CandyButton candy = button.GetComponent<CandyButton>();
            BrushChip chip = new BrushChip { Size = size, Candy = candy };
            float d = DotDiameter(size, 14f, 62f);
            chip.Dot = UITheme.NewImage("dot", candy.Face, UISprites.Circle(), UITheme.Ink);
            UITheme.At(chip.Dot.rectTransform, TextAnchor.UpperCenter, 0f, 14f + (62f - d) * 0.5f, d, d);
            chip.Label = UITheme.Heading("label", candy.Face, label + " cm", 28, UITheme.Ink, Color.clear, TextAnchor.MiddleCenter, 0f, false);
            UITheme.At(chip.Label.rectTransform, TextAnchor.LowerCenter, 0f, 10f, 130f, 36f);
            button.onClick.AddListener(() =>
            {
                OnBrushSize?.Invoke(size);
                SetBrushSize(size);
            });
            return chip;
        }

        private SwatchView NewSwatch(Transform parent, Color color, float size)
        {
            RectTransform root = UITheme.NewRect("swatch", parent);
            root.sizeDelta = new Vector2(size, size);
            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            hit.canvasRenderer.cullTransparentMesh = false;
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            SwatchView view = new SwatchView { Rect = root, Color = color };
            Image shadow = UITheme.NewImage("shadow", root, UISprites.SoftCircle(), new Color(0.1f, 0.04f, 0.3f, 0.3f));
            UITheme.At(shadow.rectTransform, TextAnchor.MiddleCenter, 0f, -size * 0.07f, size * 1.34f, size * 1.34f);

            RectTransform selected = UITheme.NewRect("selected", root);
            UITheme.At(selected, TextAnchor.MiddleCenter, 0f, 0f, size + 22f, size + 22f);
            Image plum = UITheme.NewImage("plum", selected, UISprites.Circle(), UITheme.Plum);
            UITheme.Stretch(plum.rectTransform);
            Image white = UITheme.NewImage("white", selected, UISprites.Circle(), Color.white);
            UITheme.Stretch(white.rectTransform, 4f, 4f, 4f, 4f);
            UIPop ringPop = selected.gameObject.AddComponent<UIPop>();
            ringPop.Duration = 0.32f;
            ringPop.FromScale = 0.7f;
            ringPop.Fade = false;
            selected.gameObject.SetActive(false);
            view.Selected = selected.gameObject;

            view.Outline = UITheme.NewImage("outline", root, UISprites.Circle(), UITheme.Deep(color, 0.3f));
            UITheme.Stretch(view.Outline.rectTransform);
            view.Fill = UITheme.NewImage("fill", root, UISprites.Circle(), Color.white);
            UITheme.Stretch(view.Fill.rectTransform, 3f, 3f, 3f, 3f);
            view.Fill.gameObject.AddComponent<UIGradient>().Set(UITheme.Lift(color, 0.2f), color);
            Image shine = UITheme.NewImage("shine", root, UISprites.Circle(), new Color(1f, 1f, 1f, 0.5f));
            UITheme.At(shine.rectTransform, TextAnchor.UpperLeft, size * 0.2f, size * 0.15f, size * 0.3f, size * 0.17f);
            shine.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 28f);

            Image check = UITheme.NewImage("check", root, UISprites.Icon(UIIcon.Check), Color.white);
            UITheme.At(check.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, size * 0.52f, size * 0.52f);
            UITheme.AddStroke(check, UITheme.Deep(color, 0.55f), 3f, Color.clear, Vector2.zero, 8);
            check.gameObject.SetActive(false);
            view.Check = check.gameObject;

            UIButtonFeel feel = root.gameObject.AddComponent<UIButtonFeel>();
            feel.Configure(root, null, 0f);
            return view;
        }

        private void SetSwatchColor(SwatchView view, Color color)
        {
            view.Color = color;
            view.Outline.color = UITheme.Deep(color, 0.3f);
            view.Fill.GetComponent<UIGradient>().Set(UITheme.Lift(color, 0.2f), color);
            UIStroke stroke = view.Check.GetComponent<UIStroke>();
            if (stroke != null)
            {
                stroke.StrokeColor = UITheme.Deep(color, 0.55f);
                stroke.Apply();
            }
        }

        private void PickSwatch(SwatchView swatch)
        {
            Color c = swatch.Color;
            SetPaintColor(c);
            OnPaintColor?.Invoke(c);
            UIFx.BurstAtRect(swatch.Rect, new[] { c, Color.white, UITheme.Lift(c, 0.5f) }, 11, 380f, 22f);
        }

        private void ApplyPickedColor(Color c)
        {
            currentPaint = c;
            UpdatePaintPreview(c);
            HighlightSwatches(c);
            UpdateBrushPreview();
            recentCommitAt = Time.unscaledTime + 0.7f;
            OnPaintColor?.Invoke(c);
        }

        private void SeedRecent()
        {
            recentColors.Clear();
            for (int i = 0; i < StarterRecent.Length; i++) recentColors.Add(MathX.Hex(StarterRecent[i]));
            RefreshRecent();
        }

        private void AddRecent(Color c)
        {
            for (int i = recentColors.Count - 1; i >= 0; i--)
            {
                if (Vector3.Distance(new Vector3(recentColors[i].r, recentColors[i].g, recentColors[i].b), new Vector3(c.r, c.g, c.b)) < 0.02f) recentColors.RemoveAt(i);
            }
            recentColors.Insert(0, c);
            while (recentColors.Count > recentSwatches.Count) recentColors.RemoveAt(recentColors.Count - 1);
            RefreshRecent();
        }

        private void RefreshRecent()
        {
            for (int i = 0; i < recentSwatches.Count; i++)
            {
                bool has = i < recentColors.Count;
                recentSwatches[i].Rect.gameObject.SetActive(has);
                if (has) SetSwatchColor(recentSwatches[i], recentColors[i]);
            }
            HighlightSwatches(currentPaint);
        }

        private void HighlightSwatches(Color c)
        {
            Vector3 v = new Vector3(c.r, c.g, c.b);
            for (int i = 0; i < paletteSwatches.Count; i++) SetSwatchSelected(paletteSwatches[i], v);
            for (int i = 0; i < recentSwatches.Count; i++) SetSwatchSelected(recentSwatches[i], v);
        }

        private static void SetSwatchSelected(SwatchView swatch, Vector3 rgb)
        {
            bool on = Vector3.Distance(new Vector3(swatch.Color.r, swatch.Color.g, swatch.Color.b), rgb) < 0.012f;
            if (swatch.Selected.activeSelf != on)
            {
                swatch.Selected.SetActive(on);
                swatch.Check.SetActive(on);
            }
        }

        private void UpdatePaintPreview(Color c)
        {
            if (paintSwatch != null) paintSwatch.color = c;
            if (paintHex != null) paintHex.text = MathX.ToHex(c);
            if (paintName != null) paintName.text = NameOf(c);
        }

        private static string NameOf(Color c)
        {
            string best = ColorNames[0].Key;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < ColorNames.Length; i++)
            {
                float d = MathX.LabDistance(c, MathX.Hex(ColorNames[i].Value));
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = ColorNames[i].Key;
                }
            }
            return best;
        }

        public void SetPaintColor(Color c)
        {
            currentPaint = c;
            if (picker != null) picker.SetColor(c);
            UpdatePaintPreview(c);
            AddRecent(c);
            UpdateBrushPreview();
        }

        public void SetPaintTime(float time)
        {
            if (paintTime != null) paintTime.text = MathX.FormatTime(time);
        }

        public void SetPaintPhase(bool hunt)
        {
            if (paintPhasePlate != null)
            {
                paintPhasePlate.Apply(hunt ? UITheme.Orange : UITheme.Teal);
                paintPhasePlate.SetLabel(hunt ? "THE HUNT IS ON" : "PREPARATION");
            }
            if (paintTime != null) paintTime.color = hunt ? MathX.Hex("#FFD6A0") : Color.white;
        }

        private static float DotDiameter(float size, float min, float max)
        {
            float t = Mathf.Clamp01((size - 0.01f) / 0.29f);
            return Mathf.Lerp(min, max, Mathf.Sqrt(t));
        }

        private static float SizeToSlider(float size)
        {
            return Mathf.Clamp01(Mathf.Log(Mathf.Max(0.01f, size) / 0.01f) / Mathf.Log(30f));
        }

        private static float SliderToSize(float t)
        {
            return 0.01f * Mathf.Pow(30f, Mathf.Clamp01(t));
        }

        private static string SizeText(float size)
        {
            float cm = size * 100f;
            return (cm < 10f ? cm.ToString("0.#") : Mathf.RoundToInt(cm).ToString()) + " cm";
        }

        public void SetBrushSize(float size)
        {
            SetBrushSize(size, false);
        }

        private void SetBrushSize(float size, bool fromSlider)
        {
            currentBrush = size;
            for (int i = 0; i < brushChips.Count; i++)
            {
                BrushChip chip = brushChips[i];
                bool active = Mathf.Abs(chip.Size - size) < 0.0006f;
                chip.Candy.Apply(active ? UITheme.Purple : UITheme.Glass);
                chip.Dot.color = active ? Color.white : UITheme.Ink;
                chip.Label.color = active ? Color.white : UITheme.Ink;
                UIStroke stroke = chip.Label.GetComponent<UIStroke>();
                stroke.StrokeColor = UITheme.Purple.Stroke;
                stroke.Size = active ? 3f : 0f;
                stroke.Apply();
            }
            if (sizeSlider != null && !fromSlider) sizeSlider.SetValueWithoutNotify(SizeToSlider(size));
            if (sizeValue != null) sizeValue.text = SizeText(size);
            UpdateBrushPreview();
        }

        private void UpdateBrushPreview()
        {
            if (brushPreviewDot == null) return;
            float opacity = opacitySlider != null ? opacitySlider.value : 0.55f;
            float d = DotDiameter(currentBrush, 16f, 100f);
            brushPreviewHost.sizeDelta = new Vector2(d, d);
            Color c = currentPaint;
            c.a = Mathf.Lerp(0.35f, 1f, opacity);
            brushPreviewDot.color = c;
            brushPreviewRing.color = new Color(0.17f, 0.1f, 0.42f, 0.5f);
            if (opacityValue != null) opacityValue.text = Mathf.RoundToInt(opacity * 100f) + "%";
        }

        public void SetEyedropper(bool on)
        {
            EyedropperOn = on;
            if (eyedropperCandy == null) return;
            eyedropperCandy.Apply(on ? UITheme.Orange : UITheme.Teal);
            eyedropperCandy.SetLabel(on ? "TAP THE ROOM…" : "PICK FROM ROOM");
            if (eyedropperBanner != null) eyedropperBanner.SetActive(on);
        }

        public bool EyedropperOn { get; private set; }

        private void ToggleEyedropper()
        {
            EyedropperOn = !EyedropperOn;
            SetEyedropper(EyedropperOn);
            OnEyedropperToggle?.Invoke(EyedropperOn);
        }

        private void OnResetPressed()
        {
            if (!resetArmed)
            {
                resetArmed = true;
                resetArmUntil = Time.unscaledTime + 3f;
                resetCandy.Apply(UITheme.Orange);
                resetCandy.SetLabel("TAP AGAIN!");
                return;
            }
            DisarmReset();
            OnPaintReset?.Invoke();
        }

        private void DisarmReset()
        {
            resetArmed = false;
            if (resetCandy == null) return;
            resetCandy.Apply(UITheme.Red);
            resetCandy.SetLabel("RESET BODY");
        }

        private void UpdatePaintLive()
        {
            if (resetArmed && Time.unscaledTime > resetArmUntil) DisarmReset();
            if (recentCommitAt > 0f && Time.unscaledTime > recentCommitAt)
            {
                recentCommitAt = -1f;
                AddRecent(currentPaint);
            }
        }

        public void ShowPaint(bool on)
        {
            if (paintScreen == null) return;
            paintScreen.SetActive(on);
            if (hudScreen != null) hudScreen.SetActive(!on && (State == GameState.Prep || State == GameState.Hunt));
            SetEyedropper(false);
            if (resetArmed) DisarmReset();
        }

        // ---------------------------------------------------------------- pose wheel

        private GameObject poseWheelPanel;
        private readonly Dictionary<PoseName, SelectCard> poseCards = new Dictionary<PoseName, SelectCard>();
        private PoseName currentPose = PoseName.Stand;

        private static UIIcon PoseIcon(PoseName pose)
        {
            switch (pose)
            {
                case PoseName.Crouch: return UIIcon.Crouch;
                case PoseName.Curl: return UIIcon.Curl;
                case PoseName.Lie: return UIIcon.Lie;
                case PoseName.Sit: return UIIcon.Sit;
                default: return UIIcon.Stand;
            }
        }

        private void BuildPoseWheel()
        {
            poseWheelScreen = MakeScreen("Pose Wheel");
            RectTransform card = NewModal(poseWheelScreen, "pose modal", new Vector2(1180f, 560f), "CHOOSE A POSE", UITheme.Orange);
            poseWheelPanel = card.parent.gameObject;

            Text sub = UITheme.Copy("sub", card, "The silhouette is half the disguise. Pick a shape that does not belong.", 29, UITheme.InkSoft);
            UITheme.At(sub.rectTransform, TextAnchor.UpperCenter, 0f, 96f, 1060f, 40f);

            PoseName[] poses = Poses.PlayerPoses;
            float cardWidth = 196f;
            float gap = 16f;
            float total = poses.Length * cardWidth + (poses.Length - 1) * gap;
            for (int i = 0; i < poses.Length; i++)
            {
                PoseName pose = poses[i];
                Button button = UITheme.NewCandyButton("pose " + pose, card, null, 0, new Vector2(cardWidth, 244f), UITheme.Glass, null, 10f);
                UITheme.At(button.GetComponent<RectTransform>(), TextAnchor.UpperCenter, -total * 0.5f + cardWidth * 0.5f + i * (cardWidth + gap), 158f, cardWidth, 244f);
                CandyButton candy = button.GetComponent<CandyButton>();
                SelectCard entry = new SelectCard { Rect = (RectTransform)button.transform, Candy = candy, Style = UITheme.Green };
                entry.Badge = UITheme.NewImage("badge", candy.Face, UISprites.Circle(), UITheme.Green.Bottom);
                UITheme.At(entry.Badge.rectTransform, TextAnchor.UpperCenter, 0f, 22f, 120f, 120f);
                entry.Glyph = UITheme.NewImage("glyph", entry.Badge.transform, UISprites.Icon(PoseIcon(pose)), Color.white);
                UITheme.At(entry.Glyph.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 80f, 80f);
                entry.Title = UITheme.Heading("label", candy.Face, Poses.Label(pose), 33, UITheme.Ink, Color.clear, TextAnchor.MiddleCenter, 0f, false);
                UITheme.At(entry.Title.rectTransform, TextAnchor.LowerCenter, 0f, 24f, cardWidth - 10f, 44f);
                entry.TitleStroke = entry.Title.GetComponent<UIStroke>();
                button.onClick.AddListener(() =>
                {
                    // GameManager validates headroom and updates the HUD only when the pose sticks;
                    // updating the card here too made a refused pose look selected.
                    OnPose?.Invoke(pose);
                    ShowPoseWheel(false);
                });
                poseCards[pose] = entry;
            }

            Button close = UITheme.NewCandyButton("close", card, "CANCEL", 40, new Vector2(300f, 90f), UITheme.Glass, UIIcon.Cross, -1f, false, false);
            UITheme.At(close.GetComponent<RectTransform>(), TextAnchor.LowerCenter, 0f, 38f, 300f, 90f);
            close.onClick.AddListener(() => ShowPoseWheel(false));

            poseWheelScreen.SetActive(false);
            UpdatePoseButtons();
        }

        public bool PoseWheelOpen
        {
            get { return poseWheelScreen != null && poseWheelScreen.activeSelf; }
        }

        public void ShowPoseWheel(bool on)
        {
            if (poseWheelScreen != null) poseWheelScreen.SetActive(on);
            if (on) UpdatePoseButtons();
        }

        private void UpdatePoseButtons()
        {
            foreach (KeyValuePair<PoseName, SelectCard> pair in poseCards)
            {
                bool active = pair.Key == currentPose;
                SelectCard entry = pair.Value;
                entry.Candy.Apply(active ? UITheme.Green : UITheme.Glass);
                entry.Title.color = active ? Color.white : UITheme.Ink;
                entry.TitleStroke.StrokeColor = UITheme.Green.Stroke;
                entry.TitleStroke.Size = active ? 4f : 0f;
                entry.TitleStroke.ShadowColor = active ? new Color(0.03f, 0.2f, 0.1f, 0.4f) : Color.clear;
                entry.TitleStroke.Apply();
                entry.Badge.color = active ? Color.white : UITheme.Green.Bottom;
                entry.Glyph.color = active ? UITheme.Green.Bottom : Color.white;
            }
        }

        public void SetCurrentPose(PoseName pose)
        {
            currentPose = pose;
            UpdatePoseButtons();
        }
    }
}
