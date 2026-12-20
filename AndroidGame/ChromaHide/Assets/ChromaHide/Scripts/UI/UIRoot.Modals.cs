using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    public partial class UIRoot
    {
        private void BuildPause()
        {
            pauseScreen = MakeScreen("Pause");
            RectTransform card = NewModal(pauseScreen, "pause modal", new Vector2(760f, 800f), "PAUSED", UITheme.Purple, 0.78f);

            Text sub = UITheme.Copy("sub", card, "The room is holding its breath.", 31, UITheme.InkSoft);
            UITheme.At(sub.rectTransform, TextAnchor.UpperCenter, 0f, 98f, 660f, 42f);

            Button resume = UITheme.NewCandyButton("resume", card, "RESUME", 56, new Vector2(620f, 118f), UITheme.Green, UIIcon.Play, 12f, true, true);
            UITheme.At(resume.GetComponent<RectTransform>(), TextAnchor.UpperCenter, 0f, 164f, 620f, 118f);
            resume.onClick.AddListener(() => OnResume?.Invoke());

            Button settings = UITheme.NewCandyButton("settings", card, "SETTINGS", 42, new Vector2(620f, 98f), UITheme.Purple, UIIcon.Gear);
            UITheme.At(settings.GetComponent<RectTransform>(), TextAnchor.UpperCenter, 0f, 316f, 620f, 98f);
            settings.onClick.AddListener(ShowSettings);

            Button restart = UITheme.NewCandyButton("restart", card, "RESTART ROUND", 42, new Vector2(620f, 98f), UITheme.Orange, UIIcon.Reload);
            UITheme.At(restart.GetComponent<RectTransform>(), TextAnchor.UpperCenter, 0f, 438f, 620f, 98f);
            restart.onClick.AddListener(() => OnRestart?.Invoke());

            Button quit = UITheme.NewCandyButton("quit", card, "QUIT TO MENU", 42, new Vector2(620f, 98f), UITheme.Red, UIIcon.Back);
            UITheme.At(quit.GetComponent<RectTransform>(), TextAnchor.UpperCenter, 0f, 560f, 620f, 98f);
            quit.onClick.AddListener(() => OnQuit?.Invoke());

            Text hint = UITheme.Copy("hint", card, "Tip: a boring silhouette is a safe silhouette.", 27, UITheme.InkSoft);
            UITheme.At(hint.rectTransform, TextAnchor.LowerCenter, 0f, 34f, 660f, 36f);
        }

        private UISegmented qualitySegment;
        private Button privacyButton;
        private Slider volumeSlider;
        private Slider sensitivitySlider;
        private Text volumeValue;
        private Text sensitivityValue;
        private UIToggle invertToggle;
        private UIToggle atmosphereToggle;

        private RectTransform ToggleRow(Transform parent, string label, string sub, UIIcon icon, CandyStyle style, float y, out UIToggle toggle)
        {
            RectTransform row = UITheme.NewRect("row " + label, parent);
            UITheme.At(row, TextAnchor.UpperLeft, 56f, y, 868f, 92f);
            Image back = UITheme.NewRoundedGradient("back", row, 34f, MathX.Hex("#EFE8FF"), MathX.Hex("#E1D6FF"));
            UITheme.Stretch(back.rectTransform);
            Image rim = UITheme.NewImage("rim", row, UISprites.RoundedOutline(34f, 3f), new Color(1f, 1f, 1f, 0.8f));
            rim.type = Image.Type.Sliced;
            UITheme.Stretch(rim.rectTransform);
            Image badge = UITheme.NewImage("badge", row, UISprites.Circle(), style.Bottom);
            UITheme.At(badge.rectTransform, TextAnchor.MiddleLeft, 18f, 0f, 62f, 62f);
            Image glyph = UITheme.NewImage("glyph", badge.transform, UISprites.Icon(icon), Color.white);
            UITheme.At(glyph.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 38f, 38f);
            Text title = UITheme.Heading("label", row, label, 36, UITheme.Ink, Color.clear, TextAnchor.MiddleLeft, 0f, false);
            UITheme.At(title.rectTransform, TextAnchor.UpperLeft, 98f, 10f, 480f, 42f);
            Text caption = UITheme.Caption("sub", row, sub, 24, UITheme.InkSoft, TextAnchor.MiddleLeft);
            UITheme.At(caption.rectTransform, TextAnchor.LowerLeft, 100f, 12f, 480f, 30f);
            toggle = UIToggle.Create("toggle", row, new Vector2(132f, 68f), style);
            UITheme.At((RectTransform)toggle.transform, TextAnchor.MiddleRight, 22f, 0f, 132f, 68f);
            return row;
        }

        private void BuildSettings()
        {
            settingsScreen = MakeScreen("Settings");
            RectTransform card = NewModal(settingsScreen, "settings modal", new Vector2(980f, 930f), "SETTINGS", UITheme.Blue, 0.84f);

            SectionLabel(card, "VISUAL QUALITY", TextAnchor.UpperLeft, 60f, 96f, 500f);
            qualitySegment = UISegmented.Create("quality", card, new Vector2(868f, 84f), new[] { "LOW", "BALANCED", "HIGH" }, UITheme.Green, 34);
            UITheme.At((RectTransform)qualitySegment.transform, TextAnchor.UpperLeft, 56f, 136f, 868f, 84f);
            qualitySegment.Changed = index => OnQuality?.Invoke((QualityLevel)index);

            SectionLabel(card, "MASTER VOLUME", TextAnchor.UpperLeft, 60f, 240f, 500f);
            volumeValue = UITheme.Heading("value", card, "80%", 34, UITheme.Ink, Color.clear, TextAnchor.MiddleRight, 0f, false);
            UITheme.At(volumeValue.rectTransform, TextAnchor.UpperRight, 60f, 236f, 200f, 40f);
            volumeSlider = UITheme.NewSlider("volume", card, new Vector2(868f, 64f), UITheme.Pink);
            UITheme.At(volumeSlider.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 56f, 278f, 868f, 64f);
            volumeSlider.SetValueWithoutNotify(0.8f);
            volumeSlider.onValueChanged.AddListener(v =>
            {
                volumeValue.text = Mathf.RoundToInt(v * 100f) + "%";
                OnVolume?.Invoke(v);
            });

            SectionLabel(card, "LOOK SENSITIVITY", TextAnchor.UpperLeft, 60f, 360f, 500f);
            sensitivityValue = UITheme.Heading("value", card, "1.0x", 34, UITheme.Ink, Color.clear, TextAnchor.MiddleRight, 0f, false);
            UITheme.At(sensitivityValue.rectTransform, TextAnchor.UpperRight, 60f, 356f, 200f, 40f);
            sensitivitySlider = UITheme.NewSlider("sensitivity", card, new Vector2(868f, 64f), UITheme.Orange);
            UITheme.At(sensitivitySlider.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 56f, 398f, 868f, 64f);
            sensitivitySlider.minValue = 0.4f;
            sensitivitySlider.maxValue = 2.2f;
            sensitivitySlider.SetValueWithoutNotify(1f);
            sensitivitySlider.onValueChanged.AddListener(v =>
            {
                sensitivityValue.text = v.ToString("0.0") + "x";
                OnSensitivity?.Invoke(v);
            });

            ToggleRow(card, "Invert look", "Flip the vertical drag", UIIcon.Swap, UITheme.Purple, 490f, out invertToggle);
            invertToggle.Changed = on =>
            {
                invertState = on;
                OnInvert?.Invoke(on);
            };
            ToggleRow(card, "Atmosphere", "Dust, light shafts and fog", UIIcon.Sparkle, UITheme.Teal, 598f, out atmosphereToggle);
            atmosphereToggle.Changed = on =>
            {
                atmosphereState = on;
                OnAtmosphere?.Invoke(on);
            };

            Text notes = UITheme.Copy("notes", card, "Low removes shadows and post effects. Balanced is the mobile default. High adds 2048 shadows and film grain.", 25, UITheme.InkSoft, TextAnchor.UpperLeft, true);
            UITheme.At(notes.rectTransform, TextAnchor.UpperLeft, 60f, 712f, 860f, 70f);

            Button close = UITheme.NewCandyButton("close", card, "DONE", 52, new Vector2(380f, 104f), UITheme.Green, UIIcon.Check, -1f, true, true);
            UITheme.At(close.GetComponent<RectTransform>(), TextAnchor.LowerCenter, 0f, 40f, 380f, 104f);
            close.onClick.AddListener(HideModals);

            privacyButton = UITheme.NewCandyButton("privacy", card, "PRIVACY", 28, new Vector2(220f, 84f), UITheme.Glass, UIIcon.Eye);
            UITheme.At(privacyButton.GetComponent<RectTransform>(), TextAnchor.LowerLeft, 48f, 50f, 220f, 84f);
            privacyButton.onClick.AddListener(() => OnPrivacyOptions?.Invoke());
            privacyButton.gameObject.SetActive(false);

            SetQuality(QualityLevel.Balanced);
            SetInvert(false);
            SetAtmosphere(true);
            settingsScreen.SetActive(false);
        }

        private bool invertState;
        private bool atmosphereState = true;

        public void SetQuality(QualityLevel quality)
        {
            if (qualitySegment != null) qualitySegment.Set((int)quality);
        }

        public void SetVolume(float value)
        {
            float v = Mathf.Clamp01(value);
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(v);
            if (volumeValue != null) volumeValue.text = Mathf.RoundToInt(v * 100f) + "%";
        }

        public void SetSensitivity(float value)
        {
            float v = Mathf.Clamp(value, 0.4f, 2.2f);
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(v);
            if (sensitivityValue != null) sensitivityValue.text = v.ToString("0.0") + "x";
        }

        public void SetInvert(bool on)
        {
            invertState = on;
            if (invertToggle != null) invertToggle.Set(on);
        }

        public void SetAtmosphere(bool on)
        {
            atmosphereState = on;
            if (atmosphereToggle != null) atmosphereToggle.Set(on);
        }

        private void BuildHowTo()
        {
            howToScreen = MakeScreen("How To");
            RectTransform card = NewModal(howToScreen, "howto modal", new Vector2(1480f, 840f), "HOW TO PLAY", UITheme.Pink, 0.84f);

            Text sub = UITheme.Copy("sub", card, "Three acts: prepare, paint, survive.", 32, UITheme.InkSoft);
            UITheme.At(sub.rectTransform, TextAnchor.UpperCenter, 0f, 88f, 1200f, 42f);

            string[] heads = { "PREPARE", "PAINT", "SURVIVE" };
            CandyStyle[] styles = { UITheme.Blue, UITheme.Pink, UITheme.Green };
            UIIcon[] icons = { UIIcon.Stand, UIIcon.Brush, UIIcon.Eye };
            int prepSeconds = Mathf.RoundToInt(GameConfig.PrepTime);
            int huntSeconds = Mathf.RoundToInt(GameConfig.HuntTime);
            string[] bodies =
            {
                "You have " + prepSeconds + " seconds. Walk the rooms and find a surface you can disappear into. The clock does not stop while you paint.",
                "Open the Paint Studio and tap PICK FROM ROOM to copy a colour. Drag on the body to paint, and match the wall behind you.",
                "Pick a pose that breaks your outline. When the seeker enters, hold still. Movement, bright light and a bad silhouette give you away."
            };
            string[] stats = { prepSeconds + " s", "MATCH", huntSeconds + " s" };
            string[] statLabels = { "TIME TO PREPARE", "COLOUR + SILHOUETTE", "TIME TO SURVIVE" };
            for (int i = 0; i < 3; i++)
            {
                RectTransform step = UITheme.NewRect("step " + i, card);
                UITheme.At(step, TextAnchor.UpperLeft, 50f, 176f, 430f, 420f);
                step.anchoredPosition = new Vector2(50f + i * 466f, step.anchoredPosition.y);
                Image shadow = UITheme.NewSoftShadow("shadow", step, 36f, 14f, 0.22f, new Vector2(0f, -8f));
                Image border = UITheme.NewRounded("border", step, 38f, styles[i].Deep);
                UITheme.Stretch(border.rectTransform);
                Image fill = UITheme.NewRoundedGradient("fill", step, 34f, Color.white, MathX.Hex("#F0E9FF"));
                UITheme.Stretch(fill.rectTransform, 5f, 5f, 5f, 5f);
                RectTransform head = UITheme.NewPlate("head", step, (i + 1) + "  " + heads[i], 42, new Vector2(340f, 88f), styles[i], icons[i]);
                UITheme.At(head, TextAnchor.UpperCenter, 0f, -28f, 340f, 88f);
                Text body = UITheme.Copy("body", step, bodies[i], 28, UITheme.Ink, TextAnchor.UpperCenter, true);
                UITheme.At(body.rectTransform, TextAnchor.UpperCenter, 0f, 84f, 380f, 220f);
                Text stat = UITheme.Heading("stat", step, stats[i], 56, styles[i].Bottom, styles[i].Deep, TextAnchor.MiddleCenter, 5f, false);
                UITheme.At(stat.rectTransform, TextAnchor.LowerCenter, 0f, 54f, 400f, 66f);
                Text statLabel = UITheme.Caption("stat label", step, statLabels[i], 22, UITheme.InkSoft);
                UITheme.At(statLabel.rectTransform, TextAnchor.LowerCenter, 0f, 20f, 400f, 28f);
                PopIn(step, 0.12f + i * 0.1f, new Vector2(0f, -50f), 0.55f, 0.8f);
            }

            Text controls = UITheme.Copy("controls", card,
                "Touch: left thumb moves · right thumb looks · PAINT, POSE and CROUCH on the right · pinch to zoom in the studio\nDesktop: WASD · mouse · Ctrl crouch · F paint · E eyedropper · Esc pause",
                24, UITheme.InkSoft, TextAnchor.MiddleCenter, true);
            UITheme.At(controls.rectTransform, TextAnchor.LowerCenter, 0f, 150f, 1360f, 64f);

            Button close = UITheme.NewCandyButton("close", card, "GOT IT!", 52, new Vector2(380f, 104f), UITheme.Green, UIIcon.Check, -1f, true, true);
            UITheme.At(close.GetComponent<RectTransform>(), TextAnchor.LowerCenter, 0f, 36f, 380f, 104f);
            close.onClick.AddListener(HideModals);
            howToScreen.SetActive(false);
        }

        private CandyButton resultRibbon;
        private Text resultSubtitle;
        private Text resultRating;
        private Text resultScale;
        private Image resultBadge;
        private Image resultBurst;
        private Image resultBadgeRing;
        private RectTransform resultBadgeRect;
        private readonly Text[] resultLabels = new Text[5];
        private readonly Text[] resultValues = new Text[5];
        private readonly GameObject[] resultRows = new GameObject[5];

        private void BuildResults()
        {
            resultsScreen = MakeScreen("Results");
            Dimmer(resultsScreen.transform, 0.82f);
            RectTransform pop = UITheme.NewRect("results modal", resultsScreen.transform);
            UITheme.At(pop, TextAnchor.MiddleCenter, 0f, 0f, 1180f, 760f);
            RectTransform card = UITheme.NewCard("card", pop, new Vector2(1180f, 760f));
            UITheme.Stretch(card);
            PopIn(pop, 0f, new Vector2(0f, -60f), 0.6f, 0.78f);

            RectTransform ribbon = UITheme.NewPlate("ribbon", card, "UNSEEN", 76, new Vector2(820f, 124f), UITheme.Green);
            UITheme.At(ribbon, TextAnchor.UpperCenter, 0f, -62f, 820f, 124f);
            resultRibbon = ribbon.GetComponent<CandyButton>();

            resultSubtitle = UITheme.Copy("sub", card, "The Curator walked past you twice.", 32, UITheme.InkSoft, TextAnchor.MiddleCenter, true);
            UITheme.At(resultSubtitle.rectTransform, TextAnchor.UpperCenter, 0f, 110f, 1000f, 48f);

            resultBadgeRect = UITheme.NewRect("badge", card);
            UITheme.At(resultBadgeRect, TextAnchor.UpperLeft, 70f, 176f, 300f, 300f);
            resultBurst = UITheme.NewImage("burst", resultBadgeRect, UISprites.Star(), UITheme.WithAlpha(UITheme.Sun, 0.55f));
            UITheme.At(resultBurst.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 360f, 360f);
            resultBurst.gameObject.AddComponent<UISpin>().DegreesPerSecond = 14f;
            resultBadgeRing = UITheme.NewImage("ring", resultBadgeRect, UISprites.Circle(), UITheme.Yellow.Deep);
            UITheme.At(resultBadgeRing.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 250f, 250f);
            resultBadge = UITheme.NewImage("face", resultBadgeRect, UISprites.Circle(), Color.white);
            UITheme.At(resultBadge.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 234f, 234f);
            resultBadge.gameObject.AddComponent<UIGradient>().Set(UITheme.Yellow.Top, UITheme.Yellow.Bottom);
            Image badgeGloss = UITheme.NewImage("gloss", resultBadgeRect, UISprites.Circle(), new Color(1f, 1f, 1f, 0.5f));
            UITheme.At(badgeGloss.rectTransform, TextAnchor.MiddleCenter, 0f, 68f, 150f, 66f);
            resultRating = UITheme.Heading("rating", resultBadgeRect, "S", 172, Color.white, UITheme.Yellow.Stroke, TextAnchor.MiddleCenter, 10f, true);
            UITheme.At(resultRating.rectTransform, TextAnchor.MiddleCenter, 0f, 4f, 234f, 226f);
            UIIdle badgeBob = resultBadgeRect.gameObject.AddComponent<UIIdle>();
            badgeBob.Move = new Vector2(0f, 8f);
            badgeBob.Rotate = 3f;
            badgeBob.ScaleAmount = 0.03f;
            badgeBob.Speed = 0.6f;
            badgeBob.Rebase();

            Text ratingLabel = UITheme.Caption("rating label", card, "RATING", 26, UITheme.InkSoft);
            UITheme.At(ratingLabel.rectTransform, TextAnchor.UpperLeft, 70f, 486f, 300f, 30f);
            resultScale = UITheme.Heading("scale", card, "", 40, UITheme.InkSoft, Color.clear, TextAnchor.MiddleCenter, 0f, false);
            UITheme.At(resultScale.rectTransform, TextAnchor.UpperLeft, 70f, 516f, 300f, 54f);

            for (int i = 0; i < 5; i++)
            {
                RectTransform row = UITheme.NewRect("stat " + i, card);
                UITheme.At(row, TextAnchor.UpperLeft, 450f, 190f + i * 76f, 660f, 66f);
                Image back = UITheme.NewRoundedGradient("back", row, 30f, MathX.Hex("#EFE8FF"), MathX.Hex("#DFD3FF"));
                UITheme.Stretch(back.rectTransform);
                Image dot = UITheme.NewImage("dot", row, UISprites.Circle(), i == 0 ? UITheme.Sun : UITheme.Grape);
                UITheme.At(dot.rectTransform, TextAnchor.MiddleLeft, 20f, 0f, 22f, 22f);
                resultLabels[i] = UITheme.Caption("label", row, "", 27, UITheme.InkSoft, TextAnchor.MiddleLeft);
                UITheme.At(resultLabels[i].rectTransform, TextAnchor.MiddleLeft, 58f, 0f, 340f, 40f);
                resultValues[i] = UITheme.Heading("value", row, "", 42, UITheme.Ink, Color.clear, TextAnchor.MiddleRight, 0f, false);
                UITheme.At(resultValues[i].rectTransform, TextAnchor.MiddleRight, 28f, 0f, 260f, 56f);
                resultRows[i] = row.gameObject;
                PopIn(row, 0.2f + i * 0.07f, new Vector2(60f, 0f), 0.45f, 0.9f);
            }

            Button retry = UITheme.NewCandyButton("retry", card, "PLAY AGAIN", 48, new Vector2(460f, 106f), UITheme.Yellow, UIIcon.Reload, -1f, true, true);
            UITheme.At(retry.GetComponent<RectTransform>(), TextAnchor.LowerCenter, -250f, 40f, 460f, 106f);
            retry.onClick.AddListener(() => OnRetry?.Invoke());

            Button menu = UITheme.NewCandyButton("menu", card, "MENU", 48, new Vector2(400f, 106f), UITheme.Glass, UIIcon.Back, -1f, false, false);
            UITheme.At(menu.GetComponent<RectTransform>(), TextAnchor.LowerCenter, 250f, 40f, 400f, 106f);
            menu.onClick.AddListener(() => OnMenu?.Invoke());
            resultsScreen.SetActive(false);
        }

        public void ShowResults(bool win, string title, string subtitle, string rating, string[] labels, string[] values)
        {
            if (resultsScreen == null) return;
            CandyStyle ribbonStyle = win ? UITheme.Green : UITheme.Red;
            resultRibbon.Apply(ribbonStyle);
            resultRibbon.SetLabel(title);
            resultSubtitle.text = subtitle;
            resultRating.text = rating;
            CandyStyle badgeStyle = win ? UITheme.Yellow : UITheme.Purple;
            resultBadge.GetComponent<UIGradient>().Set(badgeStyle.Top, badgeStyle.Bottom);
            resultBadgeRing.color = badgeStyle.Deep;
            resultBurst.color = UITheme.WithAlpha(win ? UITheme.Sun : UITheme.Grape, 0.5f);
            UIStroke ratingStroke = resultRating.GetComponent<UIStroke>();
            ratingStroke.StrokeColor = badgeStyle.Stroke;
            ratingStroke.Apply();

            string hot = MathX.ToHex(win ? UITheme.Tangerine : UITheme.Grape);
            string cold = MathX.ToHex(MathX.Hex("#B8ACDF"));
            string[] grades = { "S", "A", "B", "C", "D" };
            string scale = "";
            for (int i = 0; i < grades.Length; i++)
            {
                if (i > 0) scale += "  ";
                scale += grades[i] == rating ? "<color=" + hot + "><size=54>" + grades[i] + "</size></color>" : "<color=" + cold + ">" + grades[i] + "</color>";
            }
            resultScale.text = scale;

            for (int i = 0; i < resultLabels.Length; i++)
            {
                bool has = labels != null && i < labels.Length;
                resultLabels[i].text = has ? labels[i] : "";
                resultValues[i].text = values != null && i < values.Length ? values[i] : "";
                resultRows[i].SetActive(has);
            }
            if (win) UIFx.ConfettiRain(UITheme.Confetti, 110);
        }
    }
}
