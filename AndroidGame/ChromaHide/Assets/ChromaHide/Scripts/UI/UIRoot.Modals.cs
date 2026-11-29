using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    public partial class UIRoot
    {
        private void BuildPause()
        {
            pauseScreen = MakeScreen("Pause");
            Image overlay = UITheme.NewImage("overlay", pauseScreen.transform, null, UITheme.Scrim(0.8f));
            UITheme.Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;

            Image panel = UITheme.NewImage("panel", pauseScreen.transform, UITheme.PanelSprite, UITheme.PanelDeep);
            panel.type = Image.Type.Sliced;
            UITheme.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(600f, 680f));
            panel.raycastTarget = true;
            UITheme.AddShadow(panel, new Color(0f, 0.01f, 0.025f, 0.6f), new Vector2(0f, -12f));
            Image edge = UITheme.NewImage("edge", panel.transform, UITheme.PanelSprite, UITheme.Edge);
            UITheme.Stretch(edge.rectTransform, -1.5f, -1.5f, -1.5f, -1.5f);
            edge.type = Image.Type.Sliced;
            edge.fillCenter = false;
            edge.transform.SetAsFirstSibling();

            Text title = UITheme.NewText("title", panel.transform, "PAUSED", 54, UITheme.Primary, UITheme.Logo);
            UITheme.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(0f, 72f));
            UITheme.AddShadow(title, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -4f));
            Text sub = UITheme.NewText("sub", panel.transform, "The room is holding its breath.", 17, UITheme.Muted, UITheme.Body);
            UITheme.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(0f, 26f));

            Image rule = UITheme.NewImage("rule", panel.transform, UITheme.LineSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.3f));
            UITheme.Place(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -146f), new Vector2(420f, 1f));

            Button resume = UITheme.NewButton("resume", panel.transform, "RESUME", 28, new Vector2(400f, 72f),
                UITheme.Primary, UITheme.Ink, UITheme.PrimaryBright, false, UITheme.Logo);
            UITheme.Place(resume.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -180f), new Vector2(400f, 72f));
            resume.onClick.AddListener(() => OnResume?.Invoke());
            UITheme.AddShadow(resume.GetComponent<Image>(), new Color(0f, 0f, 0f, 0.4f), new Vector2(0f, -5f));

            Button settings = UITheme.NewButton("settings", panel.transform, "SETTINGS", 17, new Vector2(400f, 56f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(settings.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -276f), new Vector2(400f, 56f));
            settings.onClick.AddListener(ShowSettings);

            Button restart = UITheme.NewButton("restart", panel.transform, "RESTART ROUND", 17, new Vector2(400f, 56f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(restart.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -348f), new Vector2(400f, 56f));
            restart.onClick.AddListener(() => OnRestart?.Invoke());

            Button quit = UITheme.NewButton("quit", panel.transform, "QUIT TO MENU", 17, new Vector2(400f, 56f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(quit.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(400f, 56f));
            quit.onClick.AddListener(() => OnQuit?.Invoke());

            Text hint = UITheme.NewText("hint", panel.transform, "Tip: a boring silhouette is a safe silhouette.", 14,
                new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.7f), UITheme.Body);
            UITheme.Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(480f, 24f));
        }

        private Image[] qualityImages;
        private Text[] qualityLabels;
        private Slider volumeSlider;
        private Slider sensitivitySlider;
        private Text invertLabel;
        private Image invertImage;
        private Text atmosphereLabel;
        private Image atmosphereImage;
        private bool invertState;
        private bool atmosphereState = true;

        private void BuildSettings()
        {
            settingsScreen = MakeScreen("Settings");
            Image overlay = UITheme.NewImage("overlay", settingsScreen.transform, null, UITheme.Scrim(0.84f));
            UITheme.Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;

            Image panel = UITheme.NewImage("panel", settingsScreen.transform, UITheme.PanelSprite, UITheme.PanelDeep);
            panel.type = Image.Type.Sliced;
            UITheme.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 800f));
            panel.raycastTarget = true;
            UITheme.AddShadow(panel, new Color(0f, 0.01f, 0.025f, 0.6f), new Vector2(0f, -12f));
            Image edge = UITheme.NewImage("edge", panel.transform, UITheme.PanelSprite, UITheme.Edge);
            UITheme.Stretch(edge.rectTransform, -1.5f, -1.5f, -1.5f, -1.5f);
            edge.type = Image.Type.Sliced;
            edge.fillCenter = false;
            edge.transform.SetAsFirstSibling();

            Text title = UITheme.NewText("title", panel.transform, "SETTINGS", 42, UITheme.Primary, UITheme.Logo);
            UITheme.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(0f, 56f));
            UITheme.AddShadow(title, new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -4f));
            Text sub = UITheme.NewText("sub", panel.transform, "Tune the game to your phone.", 16, UITheme.Muted, UITheme.Body);
            UITheme.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(0f, 24f));

            Text qualityLabel = UITheme.NewText("quality label", panel.transform, "VISUAL QUALITY", 13, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(qualityLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -120f), new Vector2(300f, 20f));
            qualityImages = new Image[3];
            qualityLabels = new Text[3];
            string[] names = { "LOW", "BALANCED", "HIGH" };
            for (int i = 0; i < 3; i++)
            {
                int index = i;
                Button button = UITheme.NewButton("quality " + i, panel.transform, names[i], 17, new Vector2(200f, 54f),
                    UITheme.ButtonGhost, UITheme.Cream, Color.clear);
                UITheme.Place(button.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(56f + i * 216f, -148f), new Vector2(200f, 54f));
                button.onClick.AddListener(() => OnQuality?.Invoke((QualityLevel)index));
                qualityImages[i] = button.GetComponent<Image>();
                qualityLabels[i] = button.GetComponentInChildren<Text>();
            }

            Text volumeLabel = UITheme.NewText("volume label", panel.transform, "MASTER VOLUME", 13, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(volumeLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -238f), new Vector2(300f, 20f));
            volumeSlider = UITheme.NewSlider("volume", panel.transform, new Vector2(648f, 34f), UITheme.Primary);
            UITheme.Place(volumeSlider.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -262f), new Vector2(648f, 34f));
            volumeSlider.SetValueWithoutNotify(0.8f);
            volumeSlider.onValueChanged.AddListener(v => OnVolume?.Invoke(v));

            Text sensLabel = UITheme.NewText("sens label", panel.transform, "LOOK SENSITIVITY", 13, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(sensLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -322f), new Vector2(300f, 20f));
            sensitivitySlider = UITheme.NewSlider("sensitivity", panel.transform, new Vector2(648f, 34f), UITheme.Primary);
            UITheme.Place(sensitivitySlider.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -346f), new Vector2(648f, 34f));
            sensitivitySlider.minValue = 0.4f;
            sensitivitySlider.maxValue = 2.2f;
            sensitivitySlider.SetValueWithoutNotify(1f);
            sensitivitySlider.onValueChanged.AddListener(v => OnSensitivity?.Invoke(v));

            Button invert = UITheme.NewButton("invert", panel.transform, "INVERT LOOK", 17, new Vector2(310f, 54f),
                UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(invert.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -414f), new Vector2(310f, 54f));
            invert.onClick.AddListener(() =>
            {
                invertState = !invertState;
                SetInvert(invertState);
                OnInvert?.Invoke(invertState);
            });
            invertImage = invert.GetComponent<Image>();
            invertLabel = invert.GetComponentInChildren<Text>();

            Button atmosphere = UITheme.NewButton("atmosphere", panel.transform, "ATMOSPHERE", 17, new Vector2(310f, 54f),
                UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(atmosphere.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(394f, -414f), new Vector2(310f, 54f));
            atmosphere.onClick.AddListener(() =>
            {
                atmosphereState = !atmosphereState;
                SetAtmosphere(atmosphereState);
                OnAtmosphere?.Invoke(atmosphereState);
            });
            atmosphereImage = atmosphere.GetComponent<Image>();
            atmosphereLabel = atmosphere.GetComponentInChildren<Text>();

            Text notes = UITheme.NewText("notes", panel.transform,
                "Low removes shadows and post effects. Balanced is the mobile default. High adds 2048 shadows and film grain.",
                14, new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.75f), UITheme.Body, TextAnchor.UpperLeft);
            notes.horizontalOverflow = HorizontalWrapMode.Wrap;
            notes.verticalOverflow = VerticalWrapMode.Overflow;
            UITheme.Place(notes.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(56f, -492f), new Vector2(648f, 56f));

            Image settingsRule = UITheme.NewImage("rule", panel.transform, UITheme.LineSprite, UITheme.Rule);
            UITheme.Place(settingsRule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -568f), new Vector2(648f, 1f));

            Text saved = UITheme.NewText("saved", panel.transform, "Audio, look and atmosphere are saved automatically.", 13,
                new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.6f), UITheme.Body);
            UITheme.Place(saved.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -584f), new Vector2(648f, 22f));

            Button close = UITheme.NewButton("close", panel.transform, "CLOSE", 24, new Vector2(280f, 60f), UITheme.Primary, UITheme.Ink, UITheme.PrimaryBright, false, UITheme.Logo);
            UITheme.Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(280f, 60f));
            close.onClick.AddListener(HideModals);

            SetQuality(QualityLevel.Balanced);
            SetInvert(false);
            SetAtmosphere(true);
            settingsScreen.SetActive(false);
        }

        public void SetQuality(QualityLevel quality)
        {
            if (qualityImages == null) return;
            for (int i = 0; i < qualityImages.Length; i++)
            {
                bool active = (int)quality == i;
                qualityImages[i].color = active ? UITheme.Emerald : UITheme.ButtonGhost;
                qualityLabels[i].color = active ? UITheme.Ink : UITheme.Cream;
            }
        }

        public void SetVolume(float value)
        {
            if (volumeSlider != null) volumeSlider.SetValueWithoutNotify(Mathf.Clamp01(value));
        }

        public void SetSensitivity(float value)
        {
            if (sensitivitySlider != null) sensitivitySlider.SetValueWithoutNotify(Mathf.Clamp(value, 0.4f, 2.2f));
        }

        public void SetInvert(bool on)
        {
            invertState = on;
            if (invertLabel == null) return;
            invertLabel.text = on ? "INVERT LOOK  ·  ON" : "INVERT LOOK  ·  OFF";
            invertImage.color = on ? new Color(UITheme.Violet.r, UITheme.Violet.g, UITheme.Violet.b, 0.95f) : UITheme.ButtonGhost;
        }

        public void SetAtmosphere(bool on)
        {
            atmosphereState = on;
            if (atmosphereLabel == null) return;
            atmosphereLabel.text = on ? "ATMOSPHERE  ·  ON" : "ATMOSPHERE  ·  OFF";
            atmosphereImage.color = on ? new Color(UITheme.Emerald.r, UITheme.Emerald.g, UITheme.Emerald.b, 0.95f) : UITheme.ButtonGhost;
        }

        private void BuildHowTo()
        {
            howToScreen = MakeScreen("How To");
            Image overlay = UITheme.NewImage("overlay", howToScreen.transform, null, UITheme.Scrim(0.84f));
            UITheme.Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;

            Image panel = UITheme.NewImage("panel", howToScreen.transform, UITheme.PanelSprite, UITheme.PanelDeep);
            panel.type = Image.Type.Sliced;
            UITheme.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1080f, 760f));
            panel.raycastTarget = true;
            UITheme.AddShadow(panel, new Color(0f, 0.01f, 0.025f, 0.6f), new Vector2(0f, -12f));
            Image edge = UITheme.NewImage("edge", panel.transform, UITheme.PanelSprite, UITheme.Edge);
            UITheme.Stretch(edge.rectTransform, -1.5f, -1.5f, -1.5f, -1.5f);
            edge.type = Image.Type.Sliced;
            edge.fillCenter = false;
            edge.transform.SetAsFirstSibling();

            Text title = UITheme.NewText("title", panel.transform, "HOW TO PLAY", 42, UITheme.Primary, UITheme.Logo);
            UITheme.Place(title.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -26f), new Vector2(0f, 56f));
            UITheme.AddShadow(title, new Color(0f, 0.015f, 0.04f, 0.6f), new Vector2(0f, -4f));
            Text sub = UITheme.NewText("sub", panel.transform, "Three acts: prepare, paint, survive.", 17, UITheme.Muted, UITheme.Body);
            UITheme.Place(sub.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(0f, 26f));

            string[] heads = { "PREPARE", "PAINT", "SURVIVE" };
            Color[] accents = { UITheme.Primary, UITheme.Magenta, UITheme.Emerald };
            string[] bodies =
            {
                "You have 90 seconds. Walk the six rooms. Find a surface you can disappear into. The clock does not stop while you paint.",
                "Open the Paint Studio. Tap EYEDROPPER and touch the room to sample its lit colour. Drag the body to paint. Match the wall behind you, not the floor.",
                "Pick a pose that breaks your outline. When the seeker enters, hold still. Movement, bright light and a bad silhouette give you away. Survive 120 seconds."
            };
            for (int i = 0; i < 3; i++)
            {
                float x = -340f + i * 340f;
                Image card = UITheme.NewImage("card" + i, panel.transform, UITheme.PanelSprite, UITheme.PanelLight);
                card.type = Image.Type.Sliced;
                UITheme.Place(card.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 24f), new Vector2(310f, 300f));

                Image accent = UITheme.NewImage("accent", card.transform, UITheme.LineSprite, accents[i]);
                UITheme.Place(accent.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f));

                Text index = UITheme.NewText("index", card.transform, "0" + (i + 1), 22, new Color(accents[i].r, accents[i].g, accents[i].b, 0.9f), UITheme.Display, TextAnchor.UpperRight);
                UITheme.Place(index.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -12f), new Vector2(60f, 28f));

                Text head = UITheme.NewText("head", card.transform, heads[i], 24, accents[i], UITheme.Display, TextAnchor.UpperLeft);
                UITheme.Place(head.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(18f, -18f), new Vector2(-60f, 30f));

                Text body = UITheme.NewText("body", card.transform, bodies[i], 15, new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, 0.82f), UITheme.Body, TextAnchor.UpperLeft);
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
                body.verticalOverflow = VerticalWrapMode.Overflow;
                UITheme.Place(body.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(18f, -58f), new Vector2(-36f, 150f));

                string[] stats = { "90 s", "MATCH", "120 s" };
                string[] statLabels = { "TIME TO PREPARE", "COLOUR + SILHOUETTE", "TIME TO SURVIVE" };
                Text stat = UITheme.NewText("stat", card.transform, stats[i], 42, accents[i], UITheme.Display, TextAnchor.MiddleCenter);
                UITheme.Place(stat.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 46f), new Vector2(0f, 46f));
                Text statLabel = UITheme.NewText("stat label", card.transform, statLabels[i], 11, UITheme.Muted, UITheme.BodyBold, TextAnchor.MiddleCenter);
                UITheme.Place(statLabel.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(0f, 18f));
            }

            Text controls = UITheme.NewText("controls", panel.transform,
                "Touch: left thumb moves  ·  right thumb looks  ·  CROUCH / POSE / PAINT on the right  ·  pinch to zoom in the studio\nDesktop: WASD  ·  mouse  ·  Ctrl crouch  ·  F paint  ·  E eyedropper  ·  Esc pause",
                14, new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.8f), UITheme.Body);
            UITheme.Place(controls.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 104f), new Vector2(980f, 52f));

            Button close = UITheme.NewButton("close", panel.transform, "GOT IT", 24, new Vector2(260f, 60f), UITheme.Primary, UITheme.Ink, UITheme.PrimaryBright, false, UITheme.Logo);
            UITheme.Place(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(260f, 60f));
            close.onClick.AddListener(HideModals);
            howToScreen.SetActive(false);
        }

        private Text resultTitle;
        private Text resultSubtitle;
        private Text resultRating;
        private readonly Text[] resultLabels = new Text[5];
        private readonly Text[] resultValues = new Text[5];
        private Text resultScale;
        private Image resultGlow;

        private void BuildResults()
        {
            resultsScreen = MakeScreen("Results");
            Image overlay = UITheme.NewImage("overlay", resultsScreen.transform, null, UITheme.Scrim(0.9f));
            UITheme.Stretch(overlay.rectTransform);
            overlay.raycastTarget = true;

            resultGlow = UITheme.NewImage("glow", resultsScreen.transform, UITheme.SoftCircleSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.12f));
            UITheme.Place(resultGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(820f, 820f));

            Image panel = UITheme.NewImage("panel", resultsScreen.transform, UITheme.PanelSprite, UITheme.PanelDeep);
            panel.type = Image.Type.Sliced;
            UITheme.Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 560f));
            panel.raycastTarget = true;
            UITheme.AddShadow(panel, new Color(0f, 0.01f, 0.025f, 0.6f), new Vector2(0f, -12f));
            Image edge = UITheme.NewImage("edge", panel.transform, UITheme.PanelSprite, UITheme.Edge);
            UITheme.Stretch(edge.rectTransform, -1.5f, -1.5f, -1.5f, -1.5f);
            edge.type = Image.Type.Sliced;
            edge.fillCenter = false;
            edge.transform.SetAsFirstSibling();

            Text kicker = UITheme.NewText("kicker", panel.transform, "THE HOUSE REMEMBERS", 18, UITheme.Primary, UITheme.Display);
            UITheme.Place(kicker.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(0f, 24f));

            resultTitle = UITheme.NewText("title", panel.transform, "UNSEEN", 66, UITheme.Cream, UITheme.Logo);
            UITheme.Place(resultTitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(0f, 78f));
            UITheme.AddShadow(resultTitle, new Color(0f, 0.015f, 0.04f, 0.6f), new Vector2(0f, -5f));

            Image rule = UITheme.NewImage("rule", panel.transform, UITheme.LineSprite, UITheme.Rule);
            UITheme.Place(rule.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(520f, 1f));

            resultSubtitle = UITheme.NewText("sub", panel.transform, "The Curator walked past you twice.", 17, UITheme.Muted, UITheme.Body);
            UITheme.Place(resultSubtitle.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -122f), new Vector2(0f, 26f));

            resultRating = UITheme.NewText("rating", panel.transform, "S", 104, UITheme.Primary, UITheme.Logo);
            UITheme.Place(resultRating.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(150f, -144f), new Vector2(170f, 110f));
            UITheme.AddShadow(resultRating, new Color(0f, 0.015f, 0.04f, 0.55f), new Vector2(0f, -4f));
            Text ratingLabel = UITheme.NewText("rating label", panel.transform, "HUNT RATING", 12, UITheme.Muted, UITheme.BodyBold);
            UITheme.Place(ratingLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(150f, -250f), new Vector2(190f, 20f));

            for (int i = 0; i < 5; i++)
            {
                float y = -152f - i * 46f;
                Image statCard = UITheme.NewImage("stat card" + i, panel.transform, UITheme.PanelSoftSprite, new Color(UITheme.InkSoft.r, UITheme.InkSoft.g, UITheme.InkSoft.b, 0.62f));
                UITheme.Place(statCard.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(296f, y - 4f), new Vector2(500f, 38f));
                statCard.raycastTarget = false;
                Image statAccent = UITheme.NewImage("stat accent" + i, statCard.transform, UITheme.LineSprite, i == 0 ? UITheme.Gold : UITheme.Primary);
                UITheme.Place(statAccent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(2f, -12f));
                resultLabels[i] = UITheme.NewText("label" + i, panel.transform, "", 14, UITheme.Muted, UITheme.BodyBold, TextAnchor.MiddleLeft);
                UITheme.Place(resultLabels[i].rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(320f, y), new Vector2(300f, 30f));
                resultValues[i] = UITheme.NewText("value" + i, panel.transform, "", 26, UITheme.Cream, UITheme.Display, TextAnchor.MiddleRight);
                UITheme.Place(resultValues[i].rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-64f, y), new Vector2(300f, 30f));
            }

            resultScale = UITheme.NewText("scale", panel.transform, "", 20, UITheme.Muted, UITheme.Display);
            UITheme.Place(resultScale.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Vector2(560f, 26f));

            Button retry = UITheme.NewButton("retry", panel.transform, "PLAY AGAIN", 26, new Vector2(330f, 62f), UITheme.Primary, UITheme.Ink, Color.clear, false, UITheme.Logo);
            UITheme.Place(retry.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-180f, 26f), new Vector2(330f, 62f));
            retry.onClick.AddListener(() => OnRetry?.Invoke());

            Button menu = UITheme.NewButton("menu", panel.transform, "BACK TO MENU", 17, new Vector2(330f, 62f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(menu.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 26f), new Vector2(330f, 62f));
            menu.onClick.AddListener(() => OnMenu?.Invoke());
            resultsScreen.SetActive(false);
        }

        public void ShowResults(bool win, string title, string subtitle, string rating, string[] labels, string[] values)
        {
            if (resultsScreen == null) return;
            resultTitle.text = title;
            resultTitle.color = win ? UITheme.Primary : UITheme.Crimson;
            resultSubtitle.text = subtitle;
            resultRating.text = rating;
            resultRating.color = win ? UITheme.Primary : UITheme.Crimson;
            if (resultScale != null)
            {
                string hot = win ? MathX.ToHex(UITheme.Primary) : MathX.ToHex(UITheme.Crimson);
                string cold = MathX.ToHex(new Color(0.38f, 0.47f, 0.58f, 1f));
                string[] grades = { "S", "A", "B", "C", "D" };
                string scale = "";
                for (int i = 0; i < grades.Length; i++)
                {
                    if (i > 0) scale += "      ";
                    scale += grades[i] == rating
                        ? "<color=" + hot + ">" + grades[i] + "</color>"
                        : "<color=" + cold + ">" + grades[i] + "</color>";
                }
                resultScale.text = scale;
            }
            if (resultGlow != null) resultGlow.color = win ? new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.12f) : new Color(UITheme.Crimson.r, UITheme.Crimson.g, UITheme.Crimson.b, 0.14f);
            for (int i = 0; i < resultLabels.Length; i++)
            {
                bool has = labels != null && i < labels.Length;
                resultLabels[i].text = has ? labels[i] : "";
                resultValues[i].text = values != null && i < values.Length ? values[i] : "";
                resultLabels[i].transform.parent.gameObject.SetActive(true);
                resultLabels[i].gameObject.SetActive(has);
                resultValues[i].gameObject.SetActive(has);
            }
        }
    }
}
