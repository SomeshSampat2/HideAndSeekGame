using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    public partial class UIRoot
    {
        private ColorWheel colorWheel;
        private Slider valueSlider;
        private Slider opacitySlider;
        private Slider roughnessSlider;
        private Slider metalnessSlider;
        private Text paintHex;
        private Text paintTime;
        private Text paintPhase;
        private Text paintBrushLabel;
        private Image paintSwatch;
        private GameObject eyedropperButton;
        private Text eyedropperLabel;
        private readonly List<Image> swatchImages = new List<Image>();
        private readonly List<Color> swatches = new List<Color>();
        private readonly List<Button> brushButtons = new List<Button>();
        private readonly List<float> brushSizes = new List<float>();
        private float hue;
        private float sat = 0.35f;
        private float value = 0.72f;
        private bool settingColor;
        private float currentBrush = 0.05f;
        private static readonly Color StudioButton = new Color(0.12f, 0.2f, 0.32f, 0.98f);

        private void BuildPaint()
        {
            paintScreen = MakeScreen("Paint Studio");
            Color studioPanel = UITheme.WithAlpha(UITheme.PanelLight, 0.96f);

            Image leftScrim = UITheme.NewImage("left scrim", paintScreen.transform, UITheme.LeftFadeSprite, new Color(1f, 1f, 1f, 0.78f));
            UITheme.Place(leftScrim.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(470f, 0f));
            Image rightScrim = UITheme.NewImage("right scrim", paintScreen.transform, UITheme.RightFadeSprite, new Color(1f, 1f, 1f, 0.78f));
            UITheme.Place(rightScrim.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(430f, 0f));

            Image top = UITheme.NewImage("top bar", paintScreen.transform, UITheme.PanelSprite, studioPanel);
            top.type = Image.Type.Sliced;
            UITheme.Place(top.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 92f));
            top.raycastTarget = true;
            Image topRule = UITheme.NewImage("rule", top.transform, UITheme.LineSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.48f));
            UITheme.Place(topRule.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 1f));

            Text title = UITheme.NewText("title", top.transform, "PAINT STUDIO", 28, UITheme.Cream, UITheme.Logo, TextAnchor.MiddleLeft);
            UITheme.AddShadow(title, new Color(0f, 0f, 0f, 0.72f), new Vector2(2f, -3f));
            UITheme.Place(title.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(36f, 0f), new Vector2(260f, 0f));

            paintPhase = UITheme.NewText("phase", top.transform, "PREPARATION", 13, UITheme.Muted, UITheme.BodyBold, TextAnchor.MiddleLeft);
            UITheme.Place(paintPhase.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(300f, -2f), new Vector2(430f, 22f));

            paintTime = UITheme.NewText("time", top.transform, "1:30", 34, UITheme.Primary, UITheme.Display);
            UITheme.Place(paintTime.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 0f));

            Button done = UITheme.NewFlatButton("done", top.transform, "DONE", 22, new Vector2(160f, 56f), UITheme.Primary, UITheme.Ink, Color.clear, false, UITheme.Logo);
            UITheme.Place(done.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(160f, 56f));
            done.onClick.AddListener(() => OnPaintDone?.Invoke());

            // left panel
            Image left = UITheme.NewImage("palette", paintScreen.transform, UITheme.PanelSprite, studioPanel);
            left.type = Image.Type.Sliced;
            UITheme.Place(left.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30f, -20f), new Vector2(380f, 860f));
            left.raycastTarget = true;
            Image leftEdge = UITheme.NewImage("edge", left.transform, UITheme.PanelSprite, new Color(UITheme.Sky.r, UITheme.Sky.g, UITheme.Sky.b, 0.34f));
            UITheme.Stretch(leftEdge.rectTransform, -1f, -1f, -1f, -1f);
            leftEdge.type = Image.Type.Sliced;
            leftEdge.fillCenter = false;
            leftEdge.transform.SetAsFirstSibling();
            DecorateStudioPanel(left, UITheme.Sky, true);

            Text paletteTitle = UITheme.NewText("title", left.transform, "COLOUR", 18, UITheme.Sky, UITheme.Display, TextAnchor.UpperLeft);
            UITheme.Place(paletteTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(300f, 22f));

            RectTransform wheelRect = UITheme.NewRect("color wheel", left.transform);
            UITheme.Place(wheelRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(300f, 300f));
            Image wheelRing = UITheme.NewImage("rim", wheelRect, UITheme.RingSprite, new Color(UITheme.Sky.r, UITheme.Sky.g, UITheme.Sky.b, 0.46f));
            UITheme.Stretch(wheelRing.rectTransform, -2f, -2f, -2f, -2f);
            colorWheel = wheelRect.gameObject.AddComponent<ColorWheel>();
            colorWheel.Build(left.transform, new Vector2(300f, 300f));
            colorWheel.OnChanged = (h, s) =>
            {
                hue = h;
                sat = s;
                if (settingColor) return;
                ApplyPaintColor();
            };

            Text valueLabel = UITheme.NewText("value label", left.transform, "VALUE", 12, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(valueLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -372f), new Vector2(200f, 18f));
            valueSlider = UITheme.NewSlider("value", left.transform, new Vector2(328f, 34f), UITheme.Cream);
            UITheme.Place(valueSlider.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -394f), new Vector2(328f, 34f));
            valueSlider.SetValueWithoutNotify(value);
            valueSlider.onValueChanged.AddListener(v =>
            {
                value = v;
                if (settingColor) return;
                ApplyPaintColor();
            });

            paintSwatch = UITheme.NewImage("swatch", left.transform, UITheme.PanelSoftSprite, Color.white);
            UITheme.AddOutline(paintSwatch, new Color(1f, 1f, 1f, 0.38f), new Vector2(1f, -1f));
            UITheme.Place(paintSwatch.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -452f), new Vector2(54f, 54f));
            paintHex = UITheme.NewText("hex", left.transform, "#45C6FF", 22, UITheme.Cream, UITheme.Display, TextAnchor.MiddleLeft);
            UITheme.Place(paintHex.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(94f, -452f), new Vector2(240f, 54f));

            Text swatchLabel = UITheme.NewText("swatch label", left.transform, "RECENT", 12, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(swatchLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -528f), new Vector2(200f, 18f));
            for (int i = 0; i < 10; i++)
            {
                Image sw = UITheme.NewImage("swatch" + i, left.transform, UITheme.PanelSoftSprite, UITheme.Cream);
                UITheme.Place(sw.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f + (i % 5) * 62f, -552f - (i / 5) * 54f), new Vector2(48f, 44f));
                sw.raycastTarget = true;
                UITheme.AddOutline(sw, new Color(1f, 1f, 1f, 0.3f), new Vector2(1f, -1f));
                Button button = sw.gameObject.AddComponent<Button>();
                button.targetGraphic = sw;
                int index = i;
                button.onClick.AddListener(() =>
                {
                    if (index < swatches.Count)
                    {
                        SetPaintColor(swatches[index]);
                        OnPaintColor?.Invoke(swatches[index]);
                    }
                });
                swatchImages.Add(sw);
            }

            Text hint = UITheme.NewText("hint", left.transform, "Drag the body to paint.\nDrag the room to orbit.\nPinch to zoom.", 14,
                new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.85f), UITheme.Body, TextAnchor.LowerLeft);
            UITheme.Place(hint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(26f, 24f), new Vector2(320f, 80f));

            // right panel
            Image right = UITheme.NewImage("brush", paintScreen.transform, UITheme.PanelSprite, studioPanel);
            right.type = Image.Type.Sliced;
            UITheme.Place(right.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30f, -20f), new Vector2(350f, 860f));
            right.raycastTarget = true;
            Image rightEdge = UITheme.NewImage("edge", right.transform, UITheme.PanelSprite, new Color(UITheme.Magenta.r, UITheme.Magenta.g, UITheme.Magenta.b, 0.34f));
            UITheme.Stretch(rightEdge.rectTransform, -1f, -1f, -1f, -1f);
            rightEdge.type = Image.Type.Sliced;
            rightEdge.fillCenter = false;
            rightEdge.transform.SetAsFirstSibling();
            DecorateStudioPanel(right, UITheme.Magenta, false);

            Text brushTitle = UITheme.NewText("title", right.transform, "BRUSH", 18, UITheme.Magenta, UITheme.Display, TextAnchor.UpperLeft);
            UITheme.Place(brushTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -20f), new Vector2(300f, 22f));

            string[] labels = { "1", "2.5", "5", "10", "20", "30" };
            float[] sizes = { 0.01f, 0.025f, 0.05f, 0.1f, 0.2f, 0.3f };
            for (int i = 0; i < labels.Length; i++)
            {
                int index = i;
                Button button = UITheme.NewFlatButton("size " + labels[i], right.transform, labels[i] + " cm", 15, new Vector2(94f, 48f),
                    StudioButton, UITheme.Cream, new Color(UITheme.Sky.r, UITheme.Sky.g, UITheme.Sky.b, 0.22f));
                UITheme.Place(button.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(24f + (i % 3) * 104f, -56f - (i / 3) * 58f), new Vector2(94f, 48f));
                button.onClick.AddListener(() =>
                {
                    OnBrushSize?.Invoke(sizes[index]);
                    SetBrushSize(sizes[index]);
                });
                brushButtons.Add(button);
                brushSizes.Add(sizes[i]);
            }

            paintBrushLabel = UITheme.NewText("brush label", right.transform, "5 cm  ·  55% opacity", 13, UITheme.Muted, UITheme.Body, TextAnchor.UpperLeft);
            UITheme.Place(paintBrushLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -186f), new Vector2(300f, 20f));

            Text opacityLabel = UITheme.NewText("opacity label", right.transform, "OPACITY", 12, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(opacityLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -220f), new Vector2(200f, 18f));
            opacitySlider = UITheme.NewSlider("opacity", right.transform, new Vector2(302f, 34f), UITheme.Cream);
            UITheme.Place(opacitySlider.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -242f), new Vector2(302f, 34f));
            opacitySlider.SetValueWithoutNotify(0.55f);
            opacitySlider.onValueChanged.AddListener(v => { OnPaintOpacity?.Invoke(v); UpdateBrushLabel(); });

            Text finishLabel = UITheme.NewText("finish label", right.transform, "FINISH", 16, UITheme.Primary, UITheme.Display, TextAnchor.UpperLeft);
            UITheme.Place(finishLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -306f), new Vector2(300f, 20f));

            Text roughLabel = UITheme.NewText("rough label", right.transform, "MATTE  ·  ROUGHNESS", 12, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(roughLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -338f), new Vector2(300f, 18f));
            roughnessSlider = UITheme.NewSlider("roughness", right.transform, new Vector2(302f, 34f), UITheme.Muted);
            UITheme.Place(roughnessSlider.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -360f), new Vector2(302f, 34f));
            roughnessSlider.SetValueWithoutNotify(0.55f);
            roughnessSlider.onValueChanged.AddListener(v => OnRoughness?.Invoke(v));

            Text metalLabel = UITheme.NewText("metal label", right.transform, "METALNESS", 12, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(metalLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -414f), new Vector2(300f, 18f));
            metalnessSlider = UITheme.NewSlider("metalness", right.transform, new Vector2(302f, 34f), UITheme.Primary);
            UITheme.Place(metalnessSlider.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -436f), new Vector2(302f, 34f));
            metalnessSlider.SetValueWithoutNotify(0f);
            metalnessSlider.onValueChanged.AddListener(v => OnMetalness?.Invoke(v));

            Button dropper = UITheme.NewFlatButton("eyedropper", right.transform, "EYEDROPPER", 16, new Vector2(302f, 54f),
                new Color(UITheme.Violet.r, UITheme.Violet.g, UITheme.Violet.b, 0.48f), UITheme.Cream, new Color(UITheme.Violet.r, UITheme.Violet.g, UITheme.Violet.b, 0.6f));
            UITheme.Place(dropper.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -506f), new Vector2(302f, 54f));
            dropper.onClick.AddListener(() => ToggleEyedropper());
            eyedropperButton = dropper.gameObject;
            eyedropperLabel = dropper.GetComponentInChildren<Text>();

            Button reset = UITheme.NewFlatButton("reset", right.transform, "RESET BODY", 16, new Vector2(302f, 54f),
                UITheme.Crimson, UITheme.Ink, new Color(1f, 1f, 1f, 0.22f));
            UITheme.Place(reset.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -570f), new Vector2(302f, 54f));
            reset.onClick.AddListener(() => OnPaintReset?.Invoke());

            Text finishHint = UITheme.NewText("finish hint", right.transform, "Roughness and metalness are painted with the same brush.", 13,
                new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.75f), UITheme.Body, TextAnchor.LowerLeft);
            finishHint.horizontalOverflow = HorizontalWrapMode.Wrap;
            UITheme.Place(finishHint.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 26f), new Vector2(300f, 48f));

            SetBrushSize(0.05f);
            SetPaintColor(MathX.Hex("#45C6FF"));
            AddSwatch(MathX.Hex("#1A1816"));
            AddSwatch(MathX.Hex("#FFF5E8"));
            AddSwatch(MathX.Hex("#A78BFA"));
            AddSwatch(MathX.Hex("#FF9F5A"));
            AddSwatch(MathX.Hex("#FFC95A"));
            AddSwatch(MathX.Hex("#2EE6A7"));
            AddSwatch(MathX.Hex("#F452C4"));
            paintScreen.SetActive(false);
        }

        private void DecorateStudioPanel(Image panel, Color accent, bool left)
        {
            Image topLine = UITheme.NewImage("accent line", panel.transform, UITheme.LineSprite, new Color(accent.r, accent.g, accent.b, 0.52f));
            UITheme.Place(topLine.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(-34f, 2f));
            Image sideGlow = UITheme.NewImage("side glow", panel.transform, UITheme.LineSprite, new Color(accent.r, accent.g, accent.b, 0.16f));
            if (left)
                UITheme.Place(sideGlow.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(3f, -54f));
            else
                UITheme.Place(sideGlow.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(-3f, 0f), new Vector2(3f, -54f));
            Color[] accents = { accent, UITheme.Primary, left ? UITheme.Magenta : UITheme.Sky, UITheme.Emerald };
            for (int i = 0; i < 7; i++)
            {
                Color c = accents[i % accents.Length];
                c.a = 0.16f + (i % 3) * 0.035f;
                Image dot = UITheme.NewImage("paint dot " + i, panel.transform, UITheme.CircleSprite, c);
                float x = left ? 18f + i * 17f : -18f - i * 17f;
                float y = 12f + (i % 2) * 13f;
                float size = 7f + (i % 3) * 4f;
                Vector2 anchor = left ? new Vector2(0f, 0f) : new Vector2(1f, 0f);
                UITheme.Place(dot.rectTransform, anchor, anchor, anchor, new Vector2(x, y), new Vector2(size, size));
            }
        }

        private void ApplyPaintColor()
        {
            Color c = Color.HSVToRGB(hue, sat, value);
            paintSwatch.color = c;
            paintHex.text = MathX.ToHex(c);
            OnPaintColor?.Invoke(c);
        }

        public void SetPaintColor(Color c)
        {
            settingColor = true;
            Color.RGBToHSV(c, out hue, out sat, out float v);
            value = v;
            if (colorWheel != null) colorWheel.SetColor(c);
            if (valueSlider != null) valueSlider.SetValueWithoutNotify(v);
            if (paintSwatch != null) paintSwatch.color = c;
            if (paintHex != null) paintHex.text = MathX.ToHex(c);
            settingColor = false;
            AddSwatch(c);
        }

        public void SetPaintTime(float time)
        {
            if (paintTime != null) paintTime.text = MathX.FormatTime(time);
        }

        public void SetPaintPhase(bool hunt)
        {
            if (paintPhase != null)
            {
                paintPhase.text = hunt ? "THE HUNT  ·  STILL PAINTING" : "PREPARATION  ·  PAINT YOURSELF IN";
                paintPhase.color = hunt ? UITheme.Alert : UITheme.Muted;
            }
            if (paintTime != null) paintTime.color = hunt ? UITheme.Alert : UITheme.Primary;
        }

        public void SetBrushSize(float size)
        {
            currentBrush = size;
            for (int i = 0; i < brushButtons.Count; i++)
            {
                bool active = Mathf.Abs(brushSizes[i] - size) < 0.001f;
                Image img = brushButtons[i].GetComponent<Image>();
                img.color = active ? UITheme.Primary : StudioButton;
                Text label = brushButtons[i].GetComponentInChildren<Text>();
                label.color = active ? UITheme.Ink : UITheme.Cream;
            }
            UpdateBrushLabel();
        }

        private void UpdateBrushLabel()
        {
            if (paintBrushLabel == null) return;
            int cm = Mathf.RoundToInt(currentBrush * 100f);
            float opacity = opacitySlider != null ? opacitySlider.value : 0.55f;
            paintBrushLabel.text = cm + " cm  ·  " + Mathf.RoundToInt(opacity * 100f) + "% opacity";
        }

        public void SetEyedropper(bool on)
        {
            EyedropperOn = on;
            if (eyedropperLabel == null) return;
            eyedropperLabel.text = on ? "SAMPLING…  TAP THE ROOM" : "EYEDROPPER";
            Image img = eyedropperButton.GetComponent<Image>();
            img.color = on ? new Color(UITheme.Violet.r, UITheme.Violet.g, UITheme.Violet.b, 0.95f) : new Color(UITheme.Violet.r, UITheme.Violet.g, UITheme.Violet.b, 0.48f);
        }

        public bool EyedropperOn { get; private set; }

        private void ToggleEyedropper()
        {
            EyedropperOn = !EyedropperOn;
            SetEyedropper(EyedropperOn);
            OnEyedropperToggle?.Invoke(EyedropperOn);
        }

        public void ShowPaint(bool on)
        {
            if (paintScreen == null) return;
            paintScreen.SetActive(on);
            if (hudScreen != null) hudScreen.SetActive(!on && (State == GameState.Prep || State == GameState.Hunt));
            SetEyedropper(false);
        }

        private void AddSwatch(Color c)
        {
            for (int i = swatches.Count - 1; i >= 0; i--)
            {
                if (Vector4.Distance(swatches[i], c) < 0.02f) swatches.RemoveAt(i);
            }
            swatches.Insert(0, c);
            while (swatches.Count > swatchImages.Count) swatches.RemoveAt(swatches.Count - 1);
            for (int i = 0; i < swatchImages.Count; i++)
            {
                if (i < swatches.Count)
                {
                    swatchImages[i].color = swatches[i];
                    swatchImages[i].gameObject.SetActive(true);
                }
                else
                {
                    swatchImages[i].gameObject.SetActive(false);
                }
            }
        }

        // pose wheel
        private GameObject poseWheelPanel;
        private readonly Dictionary<PoseName, Image> poseImages = new Dictionary<PoseName, Image>();
        private readonly Dictionary<PoseName, Text> poseLabels = new Dictionary<PoseName, Text>();
        private PoseName currentPose = PoseName.Stand;

        private void BuildPoseWheel()
        {
            poseWheelScreen = MakeScreen("Pose Wheel");
            Image overlay = UITheme.NewImage("overlay", poseWheelScreen.transform, null, UITheme.Scrim(0.76f));
            UITheme.Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;

            Image panel = UITheme.NewImage("panel", poseWheelScreen.transform, UITheme.PanelSprite, UITheme.PanelDeep);
            panel.type = Image.Type.Sliced;
            UITheme.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 470f));
            panel.raycastTarget = true;
            poseWheelPanel = panel.gameObject;
            Image edge = UITheme.NewImage("edge", panel.transform, UITheme.PanelSprite, UITheme.Edge);
            UITheme.Stretch(edge.rectTransform, -1.5f, -1.5f, -1.5f, -1.5f);
            edge.type = Image.Type.Sliced;
            edge.fillCenter = false;
            edge.transform.SetAsFirstSibling();

            Text title = UITheme.NewText("title", panel.transform, "CHOOSE A POSE", 32, UITheme.Primary, UITheme.Logo);
            UITheme.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(0f, 42f));
            Text sub = UITheme.NewText("sub", panel.transform, "The silhouette is half the disguise. Pick a shape that does not belong.", 16, UITheme.Muted, UITheme.Body);
            UITheme.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(0f, 26f));

            PoseName[] poses = Poses.PlayerPoses;
            float totalWidth = poses.Length * 150f;
            for (int i = 0; i < poses.Length; i++)
            {
                PoseName pose = poses[i];
                Button button = UITheme.NewButton("pose " + pose, panel.transform, "", 17, new Vector2(134f, 150f),
                    UITheme.ButtonGhost, UITheme.Cream, Color.clear);
                UITheme.Place(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-totalWidth * 0.5f + 75f + i * 150f, -10f), new Vector2(134f, 150f));
                button.onClick.AddListener(() =>
                {
                    OnPose?.Invoke(pose);
                    SetPose(pose);
                    ShowPoseWheel(false);
                });
                Image img = button.GetComponent<Image>();
                poseImages[pose] = img;
                Text label = button.GetComponentInChildren<Text>();
                label.text = Poses.Label(pose);
                label.fontSize = 14;
                UITheme.Place(label.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(126f, 34f));
                poseLabels[pose] = label;

                Image icon = UITheme.NewImage("icon", button.transform, pose == PoseName.Lie ? UITheme.LineSprite : UITheme.DiamondSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.55f));
                UITheme.Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(30f, 30f));
            }

            Button close = UITheme.NewButton("close", panel.transform, "CANCEL", 16, new Vector2(180f, 50f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(180f, 50f));
            close.onClick.AddListener(() => ShowPoseWheel(false));

            poseWheelScreen.SetActive(false);
            UpdatePoseButtons();
        }

        public bool PoseWheelOpen => poseWheelScreen != null && poseWheelScreen.activeSelf;

        public void ShowPoseWheel(bool on)
        {
            if (poseWheelScreen != null) poseWheelScreen.SetActive(on);
            if (on) UpdatePoseButtons();
        }

        private void UpdatePoseButtons()
        {
            foreach (KeyValuePair<PoseName, Image> pair in poseImages)
            {
                bool active = pair.Key == currentPose;
                pair.Value.color = active ? UITheme.Primary : UITheme.ButtonGhost;
                poseLabels[pair.Key].color = active ? UITheme.Ink : UITheme.Cream;
            }
        }

        public void SetCurrentPose(PoseName pose)
        {
            currentPose = pose;
            UpdatePoseButtons();
        }
    }
}
