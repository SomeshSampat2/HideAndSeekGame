using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    public partial class UIRoot
    {
        private class SelectCard
        {
            public RectTransform Rect;
            public CandyButton Candy;
            public Text Title;
            public UIStroke TitleStroke;
            public Text Sub;
            public Image Badge;
            public Image Glyph;
            public GameObject Check;
            public CandyStyle Style;
            public bool Selected;
        }

        private SelectCard roleHiderCard;
        private SelectCard roleHunterCard;
        private SelectCard mapMansionCard;
        private SelectCard mapToymakerCard;
        private Text playLabel;
        private bool menuSettled;

        private void BuildMenu()
        {
            menuScreen = MakeScreen("Menu");

            Image wash = UITheme.NewImage("wash", menuScreen.transform, UISprites.Fade(UIFade.Right), UITheme.WithAlpha(UITheme.Night, 0.93f));
            UITheme.Place(wash.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1320f, 0f));
            wash.type = Image.Type.Simple;

            Image pinkGlow = UITheme.NewImage("pink glow", menuScreen.transform, UISprites.SoftCircle(), new Color(1f, 0.25f, 0.7f, 0.34f));
            UITheme.At(pinkGlow.rectTransform, TextAnchor.UpperLeft, -260f, -300f, 1000f, 1000f);
            Image blueGlow = UITheme.NewImage("blue glow", menuScreen.transform, UISprites.SoftCircle(), new Color(0.2f, 0.6f, 1f, 0.3f));
            UITheme.At(blueGlow.rectTransform, TextAnchor.LowerLeft, -200f, -360f, 1000f, 900f);

            RectTransform leftArea = UITheme.NewRect("shape area", menuScreen.transform);
            UITheme.Place(leftArea, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(1180f, 0f));
            UIBackdrop.Create(leftArea, 14, UITheme.Confetti, 41u, 36f, 120f, 0.2f);

            RectTransform column = UITheme.NewRect("menu column", menuScreen.transform);
            UITheme.Place(column, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(88f, 0f), new Vector2(800f, 0f));

            RectTransform logoWrap = Wrap("logo wrap", column, TextAnchor.UpperLeft, 0f, 62f, 800f, 300f);
            RectTransform logo = BuildLogo(logoWrap, 1f, false);
            UITheme.At(logo, TextAnchor.UpperLeft, 0f, 0f, logo.sizeDelta.x, logo.sizeDelta.y);
            PopIn(logoWrap, 0f, new Vector2(-60f, 0f), 0.65f, 0.8f);

            RectTransform sticker = UITheme.NewPlate("tagline", logoWrap, "PAINT  ·  HIDE  ·  SURVIVE", 25, new Vector2(372f, 62f), UITheme.Pink);
            UITheme.At(sticker, TextAnchor.UpperLeft, 560f, 196f, 372f, 62f);
            sticker.localRotation = Quaternion.Euler(0f, 0f, 5f);
            UIIdle stickerIdle = sticker.gameObject.AddComponent<UIIdle>();
            stickerIdle.Rotate = 2.2f;
            stickerIdle.ScaleAmount = 0.03f;
            stickerIdle.Speed = 0.5f;
            stickerIdle.Rebase();

            BuildSetupCard(column);

            RectTransform playOuter = Wrap("play wrap", column, TextAnchor.UpperLeft, 0f, 770f, 800f, 132f);
            PopIn(playOuter, 0.22f, new Vector2(0f, -50f), 0.55f, 0.8f);
            RectTransform playIdle = UITheme.NewRect("idle", playOuter);
            UITheme.Stretch(playIdle);
            UIIdle pulse = playIdle.gameObject.AddComponent<UIIdle>();
            pulse.ScaleAmount = 0.018f;
            pulse.Speed = 0.62f;
            Button play = UITheme.NewCandyButton("play", playIdle, null, 0, new Vector2(800f, 128f), UITheme.Yellow, null, 14f, true, true);
            Fit(play);
            play.onClick.AddListener(() => OnPlay?.Invoke());
            CandyButton playCandy = play.GetComponent<CandyButton>();
            Image playIcon = UITheme.NewImage("icon", playCandy.Face, UISprites.Icon(UIIcon.Play), Color.white);
            UITheme.At(playIcon.rectTransform, TextAnchor.MiddleCenter, -156f, 20f, 66f, 66f);
            UITheme.AddStroke(playIcon, UITheme.Yellow.Stroke, 5f, Color.clear, Vector2.zero, 10);
            Text playTitle = UITheme.Heading("label", playCandy.Face, "PLAY", 88, Color.white, UITheme.Yellow.Stroke);
            UITheme.At(playTitle.rectTransform, TextAnchor.MiddleCenter, 36f, 20f, 420f, 100f);
            playLabel = UITheme.Caption("sub", playCandy.Face, "ENTER THE MANSION", 25, UITheme.Yellow.Stroke, TextAnchor.MiddleCenter);
            UITheme.At(playLabel.rectTransform, TextAnchor.LowerCenter, 0f, 8f, 700f, 32f);
            playCandy.Label = playTitle;
            playCandy.LabelStroke = playTitle.GetComponent<UIStroke>();
            playCandy.StrokeSize = playCandy.LabelStroke.Size;

            RectTransform row = Wrap("secondary row", column, TextAnchor.UpperLeft, 0f, 924f, 800f, 100f);
            PopIn(row, 0.34f, new Vector2(0f, -40f), 0.5f, 0.8f);
            Button friends = UITheme.NewCandyButton("multiplayer", row, "WITH FRIENDS", 44, new Vector2(560f, 96f), UITheme.Pink, UIIcon.Friends, -1f, false, true);
            UITheme.At(friends.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 0f, 0f, 560f, 96f);
            friends.onClick.AddListener(() =>
            {
                mpMenuLevel = (int)Level;
                ShowMultiplayerHome();
            });
            Button howTo = UITheme.NewCandyButton("how to", row, "?", 64, new Vector2(96f, 96f), UITheme.Blue, null, -1f, false, true);
            UITheme.At(howTo.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 592f, 0f, 96f, 96f);
            howTo.onClick.AddListener(ShowHowTo);
            Button settings = UITheme.NewRoundButton("settings", row, UIIcon.Gear, 96f, UITheme.Purple, null, true);
            UITheme.At(settings.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 704f, 0f, 96f, 96f);
            settings.onClick.AddListener(ShowSettings);

            BuildTipCard();
            UpdateMapButtons();
            UpdateRoleButtons();
            menuSettled = true;
        }

        private void BuildSetupCard(RectTransform column)
        {
            RectTransform outer = Wrap("setup wrap", column, TextAnchor.UpperLeft, 0f, 372f, 800f, 372f);
            PopIn(outer, 0.1f, new Vector2(0f, -50f), 0.55f, 0.85f);
            RectTransform card = UITheme.NewCard("setup", outer, new Vector2(800f, 372f), 44f);
            UITheme.Stretch(card);

            SectionLabel(card, "I WANT TO BE", TextAnchor.UpperLeft, 30f, 22f, 340f);
            SectionLabel(card, "PLAY IN", TextAnchor.UpperLeft, 412f, 22f, 340f);

            roleHiderCard = BuildRoleCard(card, "role hider", UITheme.Green, UIIcon.Drop, "HIDER", "Paint · hide · survive", PlayerRole.Hider);
            UITheme.At(roleHiderCard.Rect, TextAnchor.UpperLeft, 24f, 66f, 364f, 130f);
            roleHunterCard = BuildRoleCard(card, "role hunter", UITheme.Red, UIIcon.Crosshair, "HUNTER", "Track · aim · fire", PlayerRole.Hunter);
            UITheme.At(roleHunterCard.Rect, TextAnchor.UpperLeft, 24f, 214f, 364f, 130f);

            mapMansionCard = BuildMapCard(card, "map mansion", LevelCatalog.Mansion, UITheme.Purple);
            UITheme.At(mapMansionCard.Rect, TextAnchor.UpperLeft, 412f, 66f, 364f, 130f);
            mapToymakerCard = BuildMapCard(card, "map toymaker", LevelCatalog.Toymaker, UITheme.Blue);
            UITheme.At(mapToymakerCard.Rect, TextAnchor.UpperLeft, 412f, 214f, 364f, 130f);
        }

        private SelectCard NewSelectCard(Transform parent, string name, CandyStyle style, Vector2 size)
        {
            Button button = UITheme.NewCandyButton(name, parent, null, 0, size, UITheme.Glass, null, 10f);
            SelectCard card = new SelectCard
            {
                Rect = (RectTransform)button.transform,
                Candy = button.GetComponent<CandyButton>(),
                Style = style
            };
            card.Candy.Outline.color = UITheme.Glass.Deep;

            Image checkBg = UITheme.NewImage("check", card.Candy.Face, UISprites.Circle(), Color.white);
            UITheme.At(checkBg.rectTransform, TextAnchor.UpperRight, 12f, 12f, 46f, 46f);
            UITheme.AddStroke(checkBg, style.Deep, 3f, Color.clear, Vector2.zero, 10);
            Image tick = UITheme.NewImage("tick", checkBg.transform, UISprites.Icon(UIIcon.Check), style.Bottom);
            UITheme.At(tick.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 30f, 30f);
            card.Check = checkBg.gameObject;
            return card;
        }

        private SelectCard BuildRoleCard(Transform parent, string name, CandyStyle style, UIIcon icon, string title, string sub, PlayerRole role)
        {
            Vector2 size = new Vector2(364f, 130f);
            SelectCard card = NewSelectCard(parent, name, style, size);
            card.Candy.GetComponent<Button>().onClick.AddListener(() => OnRole?.Invoke(role));
            RectTransform face = card.Candy.Face;

            card.Badge = UITheme.NewImage("badge", face, UISprites.Circle(), style.Bottom);
            UITheme.At(card.Badge.rectTransform, TextAnchor.MiddleLeft, 20f, 6f, 88f, 88f);
            UITheme.AddStroke(card.Badge, style.Deep, 4f, Color.clear, Vector2.zero, 10);
            card.Glyph = UITheme.NewImage("glyph", card.Badge.transform, UISprites.Icon(icon), Color.white);
            UITheme.At(card.Glyph.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 54f, 54f);

            card.Title = UITheme.Heading("title", face, title, 48, Color.white, style.Stroke, TextAnchor.MiddleLeft);
            UITheme.At(card.Title.rectTransform, TextAnchor.UpperLeft, 126f, 16f, size.x - 140f, 60f);
            card.TitleStroke = card.Title.GetComponent<UIStroke>();
            card.Sub = UITheme.Caption("sub", face, sub, 22, UITheme.InkSoft, TextAnchor.MiddleLeft);
            UITheme.At(card.Sub.rectTransform, TextAnchor.LowerLeft, 128f, 26f, size.x - 150f, 32f);
            return card;
        }

        private SelectCard BuildMapCard(Transform parent, string name, LevelDefinition level, CandyStyle style)
        {
            Vector2 size = new Vector2(364f, 130f);
            SelectCard card = NewSelectCard(parent, name, style, size);
            card.Candy.GetComponent<Button>().onClick.AddListener(() => OnMap?.Invoke(level.Id));
            RectTransform face = card.Candy.Face;

            Image thumb = UITheme.NewImage("thumb", face, UISprites.MapThumb(level.Id), Color.white);
            thumb.type = Image.Type.Simple;
            UITheme.At(thumb.rectTransform, TextAnchor.MiddleLeft, 14f, 5f, 146f, 94f);
            Image thumbRim = UITheme.NewImage("rim", thumb.transform, UISprites.RoundedOutline(14f, 3f), new Color(1f, 1f, 1f, 0.95f));
            thumbRim.type = Image.Type.Sliced;
            UITheme.Stretch(thumbRim.rectTransform);
            card.Badge = thumbRim;

            card.Sub = UITheme.Caption("tag", face, level.MapNumber, 21, UITheme.InkSoft, TextAnchor.MiddleLeft);
            UITheme.At(card.Sub.rectTransform, TextAnchor.UpperLeft, 176f, 20f, 170f, 26f);
            card.Title = UITheme.Heading("title", face, level.MenuTitle, 31, Color.white, style.Stroke, TextAnchor.UpperLeft);
            card.Title.horizontalOverflow = HorizontalWrapMode.Wrap;
            card.Title.verticalOverflow = VerticalWrapMode.Truncate;
            card.Title.resizeTextForBestFit = true;
            card.Title.resizeTextMinSize = 20;
            card.Title.resizeTextMaxSize = 31;
            card.Title.lineSpacing = 0.86f;
            UITheme.At(card.Title.rectTransform, TextAnchor.UpperLeft, 174f, 46f, 182f, 74f);
            card.TitleStroke = card.Title.GetComponent<UIStroke>();
            return card;
        }

        private void BuildTipCard()
        {
            RectTransform bubble = Wrap("tip wrap", menuScreen.transform, TextAnchor.UpperRight, 84f, 70f, 560f, 196f);
            PopIn(bubble, 0.55f, new Vector2(60f, 0f), 0.6f, 0.8f);
            RectTransform idle = UITheme.NewRect("idle", bubble);
            UITheme.Stretch(idle);
            UIIdle bob = idle.gameObject.AddComponent<UIIdle>();
            bob.Move = new Vector2(0f, 6f);
            bob.Speed = 0.3f;
            RectTransform card = UITheme.NewCard("tip", idle, new Vector2(560f, 176f), 40f, false);
            UITheme.At(card, TextAnchor.LowerCenter, 0f, 0f, 560f, 176f);
            RectTransform ribbon = UITheme.NewPlate("ribbon", card, "PRO TIP", 34, new Vector2(214f, 66f), UITheme.Yellow, UIIcon.Star);
            UITheme.At(ribbon, TextAnchor.UpperLeft, 26f, -30f, 214f, 66f);
            ribbon.localRotation = Quaternion.Euler(0f, 0f, 3f);
            Text tip = UITheme.NewText("text", card, "", 29, UITheme.Ink, UITheme.Body, TextAnchor.UpperLeft);
            tip.horizontalOverflow = HorizontalWrapMode.Wrap;
            UITheme.At(tip.rectTransform, TextAnchor.UpperLeft, 32f, 56f, 500f, 100f);
            tip.gameObject.AddComponent<UIPop>().Duration = 0.4f;
            UITipCycler cycler = card.gameObject.AddComponent<UITipCycler>();
            cycler.Target = tip;
            cycler.Tips = new[]
            {
                "Sample the wall behind you, not the floor under your feet.",
                "Colour is half the disguise. The silhouette is the other half.",
                "The seeker judges you from eye height. A perfect colour can still fail in the light.",
                "Curl up in a corner. A boring shape is a safe shape."
            };
        }

        private void UpdateRoleButtons()
        {
            if (roleHiderCard == null) return;
            ApplyCard(roleHiderCard, Role == PlayerRole.Hider);
            ApplyCard(roleHunterCard, Role == PlayerRole.Hunter);
            LevelDefinition level = LevelCatalog.Get(Level);
            if (playLabel != null) playLabel.text = Role == PlayerRole.Hider ? level.PlayHider : level.PlayHunter;
        }

        private void UpdateMapButtons()
        {
            if (mapMansionCard == null) return;
            ApplyCard(mapMansionCard, Level == LevelId.Mansion);
            ApplyCard(mapToymakerCard, Level == LevelId.Toymaker);
        }

        private void ApplyCard(SelectCard card, bool selected)
        {
            bool gained = selected && !card.Selected && menuSettled;
            card.Selected = selected;
            card.Candy.Apply(selected ? card.Style : UITheme.Glass);
            card.Title.color = selected ? Color.white : UITheme.Ink;
            card.TitleStroke.StrokeColor = card.Style.Stroke;
            card.TitleStroke.Size = selected ? 5f : 0f;
            card.TitleStroke.ShadowColor = selected ? new Color(card.Style.Stroke.r * 0.35f, card.Style.Stroke.g * 0.35f, card.Style.Stroke.b * 0.35f, 0.4f) : Color.clear;
            card.TitleStroke.Apply();
            card.Sub.color = selected ? new Color(1f, 1f, 1f, 0.92f) : UITheme.InkSoft;
            if (card.Glyph != null)
            {
                card.Badge.color = selected ? Color.white : card.Style.Bottom;
                card.Glyph.color = selected ? card.Style.Bottom : Color.white;
            }
            card.Check.SetActive(selected);
            if (gained) UIFx.BurstAtRect(card.Rect, new[] { card.Style.Top, Color.white, UITheme.Sun }, 16, 460f, 26f);
        }
    }

    public class UITipCycler : MonoBehaviour
    {
        public Text Target;
        public string[] Tips;
        public float Interval = 6.5f;

        private int index;
        private float clock;

        private void OnEnable()
        {
            index = 0;
            clock = 0f;
            Apply();
        }

        private void Start()
        {
            // Target and Tips are assigned right after AddComponent, so OnEnable saw nulls and the
            // card stayed blank until the first cycle. Fill it in on the first frame instead.
            clock = 0f;
            Apply();
        }

        private void Update()
        {
            if (Tips == null || Tips.Length == 0) return;
            clock += Time.unscaledDeltaTime;
            if (clock < Interval) return;
            clock = 0f;
            index = (index + 1) % Tips.Length;
            Apply();
        }

        private void Apply()
        {
            if (Target == null || Tips == null || Tips.Length == 0) return;
            Target.text = Tips[index];
            UIPop pop = Target.GetComponent<UIPop>();
            if (pop != null)
            {
                pop.enabled = false;
                pop.enabled = true;
            }
        }
    }
}
