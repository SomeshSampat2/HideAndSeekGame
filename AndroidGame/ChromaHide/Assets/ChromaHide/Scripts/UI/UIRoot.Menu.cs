using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    public partial class UIRoot
    {
        private class RoleCardRefs
        {
            public Image Fill;
            public Image Accent;
            public Shadow Shadow;
            public Color AccentColor;
            public Text Kicker;
            public Text Title;
            public Text Sub;
            public Text Index;
        }

        private RoleCardRefs roleHiderCard;
        private RoleCardRefs roleHunterCard;
        private RoleCardRefs mapMansionCard;
        private RoleCardRefs mapToymakerCard;
        private Text playLabel;

        private void BuildMenu()
        {
            menuScreen = MakeScreen("Menu");

            Image fade = UITheme.NewImage("left fade", menuScreen.transform, UITheme.LeftFadeSprite, Color.white);
            UITheme.Stretch(fade.rectTransform);
            fade.raycastTarget = false;

            Image bottom = UITheme.NewImage("bottom fade", menuScreen.transform, UITheme.GradientSprite, UITheme.Scrim(0.7f));
            UITheme.Place(bottom.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 300f));
            bottom.raycastTarget = false;

            Image glow = UITheme.NewImage("title glow", menuScreen.transform, UITheme.SoftCircleSprite, new Color(UITheme.Magenta.r, UITheme.Magenta.g, UITheme.Magenta.b, 0.1f));
            UITheme.Place(glow.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(330f, -270f), new Vector2(960f, 960f));
            glow.raycastTarget = false;

            Image glow2 = UITheme.NewImage("hunt glow", menuScreen.transform, UITheme.SoftCircleSprite, new Color(UITheme.Sky.r, UITheme.Sky.g, UITheme.Sky.b, 0.07f));
            UITheme.Place(glow2.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(780f, 220f), new Vector2(900f, 700f));
            glow2.raycastTarget = false;

            RectTransform column = UITheme.NewRect("menu column", menuScreen.transform);
            UITheme.Place(column, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110f, 0f), new Vector2(800f, 1080f));
            column.gameObject.AddComponent<UIIntro>().Delay = 0.02f;

            Image pill = UITheme.NewPill("kicker", column, "PAINT   ·   HIDE   ·   SURVIVE", 13,
                UITheme.PanelDeep, UITheme.Primary, Color.clear);
            UITheme.Place(pill.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -76f), new Vector2(344f, 36f));

            Text wordmark = UITheme.NewText("wordmark", column, "<color=#F3F7FB>CHROMA</color>\n<color=#F452C4>HIDE</color>", 118, Color.white, UITheme.Logo, TextAnchor.UpperLeft);
            wordmark.lineSpacing = 0.8f;
            UITheme.Place(wordmark.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(-6f, -116f), new Vector2(800f, 300f));
            UITheme.AddShadow(wordmark, new Color(0f, 0.015f, 0.04f, 0.7f), new Vector2(0f, -7f));

            Image swipe = UITheme.NewImage("swipe", column, UITheme.LineSprite, new Color(UITheme.Sky.r, UITheme.Sky.g, UITheme.Sky.b, 0.9f));
            UITheme.Place(swipe.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(4f, -396f), new Vector2(250f, 5f));

            Text subtitle = UITheme.NewText("subtitle", column, "Paint yourself into the room.\nFold your body into a shape that does not belong.", 20,
                new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, 0.8f), UITheme.Body, TextAnchor.UpperLeft);
            subtitle.horizontalOverflow = HorizontalWrapMode.Wrap;
            UITheme.Place(subtitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(2f, -414f), new Vector2(690f, 68f));

            Image rule = UITheme.NewImage("rule", column, UITheme.LineSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.32f));
            UITheme.Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(2f, -496f), new Vector2(700f, 1f));

            Image roleDiamond = UITheme.NewImage("role diamond", column, UITheme.DiamondSprite, UITheme.Primary);
            UITheme.Place(roleDiamond.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(2f, -518f), new Vector2(9f, 9f));

            Text roleLabel = UITheme.NewText("role label", column, "CHOOSE YOUR ROLE", 13, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(roleLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -512f), new Vector2(500f, 22f));

            roleHiderCard = BuildRoleCard(column, "role hider", "01", "HIDER", "Paint  ·  hide  ·  survive", PlayerRole.Hider, UITheme.Emerald);
            UITheme.Place(roleHiderCard.Fill.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -542f), new Vector2(390f, 118f));

            roleHunterCard = BuildRoleCard(column, "role hunter", "02", "HUNTER", "Track  ·  aim  ·  fire", PlayerRole.Hunter, UITheme.Crimson);
            UITheme.Place(roleHunterCard.Fill.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(410f, -542f), new Vector2(390f, 118f));

            mapMansionCard = BuildMapCard(column, "map mansion", LevelCatalog.Mansion, UITheme.Violet);
            UITheme.Place(mapMansionCard.Fill.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -682f), new Vector2(390f, 104f));

            mapToymakerCard = BuildMapCard(column, "map toymaker", LevelCatalog.Toymaker, UITheme.Alert);
            UITheme.Place(mapToymakerCard.Fill.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(410f, -682f), new Vector2(390f, 104f));

            Button play = UITheme.NewButton("play", column, "ENTER THE MANSION", 34, new Vector2(520f, 96f),
                UITheme.Primary, UITheme.Ink, UITheme.PrimaryBright, false, UITheme.Logo);
            UITheme.Place(play.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -802f), new Vector2(520f, 96f));
            play.onClick.AddListener(() => OnPlay?.Invoke());
            playLabel = play.GetComponentInChildren<Text>();
            UITheme.AddShadow(play.GetComponent<Image>(), new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, -6f));

            Image shine = UITheme.NewImage("shine", play.transform, UITheme.GradientSprite, new Color(1f, 1f, 1f, 0.2f));
            UITheme.Stretch(shine.rectTransform);
            shine.transform.SetSiblingIndex(1);

            Button multiplayer = UITheme.NewButton("multiplayer", column, "WITH FRIENDS", 22, new Vector2(260f, 96f),
                UITheme.Magenta, UITheme.Ink, Color.clear, false, UITheme.Logo);
            UITheme.Place(multiplayer.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(540f, -802f), new Vector2(260f, 96f));
            multiplayer.onClick.AddListener(() =>
            {
                mpMenuLevel = (int)Level;
                ShowMultiplayerHome();
            });

            Button howTo = UITheme.NewButton("how to", column, "HOW TO PLAY", 16, new Vector2(390f, 58f),
                UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(howTo.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -918f), new Vector2(390f, 58f));
            howTo.onClick.AddListener(ShowHowTo);

            Button settings = UITheme.NewButton("settings", column, "SETTINGS", 16, new Vector2(390f, 58f),
                UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(settings.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(410f, -918f), new Vector2(390f, 58f));
            settings.onClick.AddListener(ShowSettings);

            Text footer = UITheme.NewText("footer", column, "v0.9   ·   SINGLE PLAYER   ·   NO SECOND CHANCES", 12,
                new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.6f), UITheme.Body, TextAnchor.LowerLeft);
            UITheme.Place(footer.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(2f, 32f), new Vector2(700f, 22f));

            BuildFieldNotes();
            UpdateMapButtons();
            UpdateRoleButtons();
        }

        private void BuildFieldNotes()
        {
            Image fade = UITheme.NewImage("notes fade", menuScreen.transform, UITheme.RightFadeSprite, Color.white);
            UITheme.Place(fade.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(820f, 520f));
            fade.raycastTarget = false;

            RectTransform notes = UITheme.NewRect("field notes", menuScreen.transform);
            UITheme.Place(notes, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-84f, 78f), new Vector2(470f, 300f));
            UIIntro intro = notes.gameObject.AddComponent<UIIntro>();
            intro.Delay = 0.16f;
            intro.OffsetX = 48f;

            Text notesTitle = UITheme.NewText("title", notes, "FIELD NOTES", 28, UITheme.Sky, UITheme.Display, TextAnchor.UpperLeft);
            UITheme.Place(notesTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(360f, 32f));

            Image rule = UITheme.NewImage("rule", notes, UITheme.LineSprite, new Color(UITheme.Sky.r, UITheme.Sky.g, UITheme.Sky.b, 0.4f));
            UITheme.Place(rule.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -40f), new Vector2(440f, 1f));

            string[] tips =
            {
                "Sample the wall behind you, not the floor under your feet.",
                "Colour is half the disguise. The silhouette is the other half.",
                "The seeker judges you from eye height. A perfect colour can still fail in the light."
            };
            Color[] noteColors = { UITheme.Primary, UITheme.Emerald, UITheme.Magenta };
            for (int i = 0; i < tips.Length; i++)
            {
                Text index = UITheme.NewText("index" + i, notes, "0" + (i + 1), 34, noteColors[i], UITheme.Logo, TextAnchor.UpperLeft);
                UITheme.Place(index.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, -56f - i * 76f), new Vector2(58f, 44f));

                Text tip = UITheme.NewText("tip" + i, notes, tips[i], 14, new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, 0.76f), UITheme.Body, TextAnchor.UpperLeft);
                tip.horizontalOverflow = HorizontalWrapMode.Wrap;
                tip.verticalOverflow = VerticalWrapMode.Overflow;
                UITheme.Place(tip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(64f, -54f - i * 76f), new Vector2(406f, 60f));
            }
        }

        private void BuildRoleGlyph(RectTransform parent, PlayerRole role, Color accent)
        {
            Image backing = UITheme.NewImage("glyph backing", parent, UITheme.CircleSprite, new Color(accent.r, accent.g, accent.b, 0.13f));
            UITheme.Place(backing.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-56f, -30f), new Vector2(54f, 54f));
            Image rim = UITheme.NewImage("glyph rim", backing.transform, UITheme.RingSprite, new Color(accent.r, accent.g, accent.b, 0.48f));
            UITheme.Stretch(rim.rectTransform, -1f, -1f, -1f, -1f);
            if (role == PlayerRole.Hider)
            {
                Image drop = UITheme.NewImage("paint drop", backing.transform, UITheme.CircleSprite, new Color(accent.r, accent.g, accent.b, 0.9f));
                UITheme.Place(drop.rectTransform, new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.43f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(24f, 24f));
                Image tip = UITheme.NewImage("paint tip", backing.transform, UITheme.DiamondSprite, new Color(accent.r, accent.g, accent.b, 0.9f));
                UITheme.Place(tip.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(17f, 17f));
                Image shine = UITheme.NewImage("paint shine", backing.transform, UITheme.CircleSprite, new Color(1f, 1f, 1f, 0.48f));
                UITheme.Place(shine.rectTransform, new Vector2(0.41f, 0.51f), new Vector2(0.41f, 0.51f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(7f, 7f));
            }
            else
            {
                Image ring = UITheme.NewImage("scope ring", backing.transform, UITheme.RingSprite, new Color(accent.r, accent.g, accent.b, 0.92f));
                UITheme.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(29f, 29f));
                for (int i = 0; i < 4; i++)
                {
                    Image tick = UITheme.NewImage("scope tick", backing.transform, UITheme.LineSprite, new Color(accent.r, accent.g, accent.b, 0.82f));
                    Vector2 center = i == 0 ? new Vector2(0f, 15f) : i == 1 ? new Vector2(0f, -15f) : i == 2 ? new Vector2(15f, 0f) : new Vector2(-15f, 0f);
                    UITheme.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), center, i < 2 ? new Vector2(2f, 9f) : new Vector2(9f, 2f));
                }
                Image core = UITheme.NewImage("scope core", backing.transform, UITheme.CircleSprite, new Color(1f, 1f, 1f, 0.72f));
                UITheme.Place(core.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, 5f));
            }
        }

        private RoleCardRefs BuildRoleCard(Transform parent, string name, string index, string title, string sub, PlayerRole role, Color accent)
        {
            RectTransform rect = UITheme.NewRect(name, parent);
            Image fill = rect.gameObject.AddComponent<Image>();
            fill.sprite = UITheme.ButtonSprite;
            fill.type = Image.Type.Sliced;
            fill.color = UITheme.PanelLight;
            fill.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => OnRole?.Invoke(role));

            Shadow shadow = fill.gameObject.AddComponent<Shadow>();
            shadow.effectColor = UITheme.Deep(accent);
            shadow.effectDistance = new Vector2(0f, -7f);
            shadow.useGraphicAlpha = true;

            Image accentBar = UITheme.NewImage("accent", rect, UITheme.LineSprite, accent);
            UITheme.Place(accentBar.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, -26f));
            BuildRoleGlyph(rect, role, accent);

            RoleCardRefs card = new RoleCardRefs
            {
                Fill = fill,
                Accent = accentBar,
                Shadow = shadow,
                AccentColor = accent,
                Kicker = UITheme.NewText("kicker", rect, "PLAY AS", 11, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft),
                Title = UITheme.NewText("title", rect, title, 44, UITheme.Cream, UITheme.Logo, TextAnchor.UpperLeft),
                Sub = UITheme.NewText("sub", rect, sub, 13, UITheme.Muted, UITheme.Body, TextAnchor.UpperLeft),
                Index = UITheme.NewText("index", rect, index, 24, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.6f), UITheme.Display, TextAnchor.UpperRight)
            };

            UITheme.Place(card.Kicker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(240f, 18f));
            UITheme.Place(card.Title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(21f, -30f), new Vector2(320f, 54f));
            UITheme.Place(card.Sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -84f), new Vector2(340f, 22f));
            UITheme.Place(card.Index.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -12f), new Vector2(70f, 30f));
            return card;
        }

        private RoleCardRefs BuildMapCard(Transform parent, string name, LevelDefinition level, Color accent)
        {
            RectTransform rect = UITheme.NewRect(name, parent);
            Image fill = rect.gameObject.AddComponent<Image>();
            fill.sprite = UITheme.ButtonSprite;
            fill.type = Image.Type.Sliced;
            fill.color = UITheme.PanelDeep;
            fill.raycastTarget = true;

            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.05f, 1.05f, 1.05f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => OnMap?.Invoke(level.Id));

            Shadow shadow = fill.gameObject.AddComponent<Shadow>();
            shadow.effectColor = UITheme.Deep(accent);
            shadow.effectDistance = new Vector2(0f, -7f);
            shadow.useGraphicAlpha = true;

            Image accentBar = UITheme.NewImage("accent", rect, UITheme.LineSprite, accent);
            UITheme.Place(accentBar.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(5f, -22f));

            RoleCardRefs card = new RoleCardRefs
            {
                Fill = fill,
                Accent = accentBar,
                Shadow = shadow,
                AccentColor = accent,
                Kicker = UITheme.NewText("kicker", rect, level.MapNumber, 11, UITheme.Muted, UITheme.BodyBold, TextAnchor.UpperLeft),
                Title = UITheme.NewText("title", rect, level.MenuTitle, 24, UITheme.Cream, UITheme.Display, TextAnchor.UpperLeft),
                Sub = UITheme.NewText("sub", rect, level.MenuSubtitle, 12, UITheme.Muted, UITheme.Body, TextAnchor.UpperLeft),
                Index = UITheme.NewText("index", rect, level.Id == LevelId.Mansion ? "01" : "02", 22, new Color(accent.r, accent.g, accent.b, 0.72f), UITheme.Display, TextAnchor.UpperRight)
            };
            card.Title.horizontalOverflow = HorizontalWrapMode.Overflow;
            card.Sub.horizontalOverflow = HorizontalWrapMode.Wrap;

            UITheme.Place(card.Kicker.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -12f), new Vector2(120f, 18f));
            UITheme.Place(card.Title.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(21f, -30f), new Vector2(326f, 34f));
            UITheme.Place(card.Sub.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(23f, -68f), new Vector2(335f, 30f));
            UITheme.Place(card.Index.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -10f), new Vector2(58f, 28f));
            return card;
        }

        private void UpdateRoleButtons()
        {
            if (roleHiderCard == null) return;
            ApplyRoleCard(roleHiderCard, Role == PlayerRole.Hider);
            ApplyRoleCard(roleHunterCard, Role == PlayerRole.Hunter);
            LevelDefinition level = LevelCatalog.Get(Level);
            if (playLabel != null)
                playLabel.text = Role == PlayerRole.Hider ? level.PlayHider : level.PlayHunter;
        }

        private void UpdateMapButtons()
        {
            if (mapMansionCard == null) return;
            ApplyMapCard(mapMansionCard, Level == LevelId.Mansion);
            ApplyMapCard(mapToymakerCard, Level == LevelId.Toymaker);
        }

        private Color SelectedAccent(Color accent)
        {
            Color c = Color.Lerp(accent, UITheme.PanelLight, 0.14f);
            c.a = 1f;
            return c;
        }

        private void ApplyMapCard(RoleCardRefs card, bool selected)
        {
            card.Fill.color = selected ? SelectedAccent(card.AccentColor) : UITheme.PanelDeep;
            card.Accent.color = selected ? new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.82f) : new Color(card.AccentColor.r, card.AccentColor.g, card.AccentColor.b, 0.65f);
            card.Kicker.color = selected ? new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.62f) : UITheme.Muted;
            card.Title.color = selected ? UITheme.Ink : UITheme.Cream;
            card.Sub.color = selected ? new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.72f) : new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.9f);
            card.Index.color = selected ? new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.45f) : new Color(card.AccentColor.r, card.AccentColor.g, card.AccentColor.b, 0.85f);
        }

        private void ApplyRoleCard(RoleCardRefs card, bool selected)
        {
            card.Fill.color = selected ? SelectedAccent(card.AccentColor) : UITheme.PanelLight;
            card.Shadow.effectColor = UITheme.Deep(card.AccentColor);
            card.Accent.color = selected ? new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.8f) : new Color(card.AccentColor.r, card.AccentColor.g, card.AccentColor.b, 0.65f);
            card.Kicker.color = selected ? new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.6f) : UITheme.Muted;
            card.Title.color = selected ? UITheme.Ink : UITheme.Cream;
            card.Sub.color = selected ? new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.72f) : new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.9f);
            card.Index.color = selected ? new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.4f) : new Color(card.AccentColor.r, card.AccentColor.g, card.AccentColor.b, 0.85f);
        }
    }
}
