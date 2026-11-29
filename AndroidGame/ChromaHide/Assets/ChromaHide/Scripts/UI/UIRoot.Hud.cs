using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    public partial class UIRoot
    {
        private Text hudPhase;
        private Text hudTime;
        private Text hudMap;
        private Text hudRoom;
        private Text hudObjective;
        private Text hudBlendText;
        private Text hudAmmoText;
        private Text hudHidersText;
        private Text hudPoseLabel;
        private Text hudCrouchLabel;
        private Image hudBlendFill;
        private Image hudBlendSwatch;
        private Image hudDetectionFill;
        private Image hudVignette;
        private Image hudTimerFill;
        private GameObject hudBlendPanel;
        private GameObject hudHiderControls;
        private GameObject hudHunterControls;
        private GameObject hudPaintButton;
        private GameObject hudReloadButton;
        private GameObject hudAmmoPanel;
        private GameObject hudDetection;
        private GameObject hudJoystick;
        private RectTransform hudJoystickRect;
        private RectTransform hudJoystickKnob;
        private readonly Image[] ammoPips = new Image[6];
        private GameObject hudCrosshair;
        private Image crosshairRing;
        private Image crosshairDot;
        private readonly RectTransform[] crosshairTicks = new RectTransform[4];
        private GameObject hitMarkerRoot;
        private readonly Image[] hitMarkerImages = new Image[4];
        private float crosshairSpread = 1f;
        private float crosshairTarget = 1f;
        private float hitMarkerTime;
        private float danger;

        private void BuildHud()
        {
            hudScreen = MakeScreen("HUD");

            hudVignette = UITheme.NewImage("vignette", hudScreen.transform, UITheme.VignetteSprite, new Color(1f, 1f, 1f, 0f));
            UITheme.Stretch(hudVignette.rectTransform);
            hudVignette.raycastTarget = false;

            // room label
            hudMap = UITheme.NewText("map kicker", hudScreen.transform, "THE GRAND MANSION", 13, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.9f), UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(hudMap.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -32f), new Vector2(500f, 22f));
            hudRoom = UITheme.NewText("room", hudScreen.transform, "THE GRAND BALLROOM", 30, UITheme.Cream, UITheme.Display, TextAnchor.UpperLeft);
            UITheme.Place(hudRoom.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -52f), new Vector2(600f, 38f));

            // timer
            Image timerPanel = UITheme.NewImage("timer panel", hudScreen.transform, UITheme.PanelSprite, UITheme.PanelDeep);
            timerPanel.type = Image.Type.Sliced;
            UITheme.Place(timerPanel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(330f, 100f));
            Image timerEdge = UITheme.NewImage("edge", timerPanel.transform, UITheme.PanelSprite, UITheme.Edge);
            UITheme.Stretch(timerEdge.rectTransform, -1f, -1f, -1f, -1f);
            timerEdge.type = Image.Type.Sliced;
            timerEdge.fillCenter = false;
            timerEdge.transform.SetAsFirstSibling();

            hudPhase = UITheme.NewText("phase", timerPanel.transform, "PREPARATION", 13, UITheme.Primary, UITheme.BodyBold);
            UITheme.Place(hudPhase.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(0f, 20f));
            hudTime = UITheme.NewText("time", timerPanel.transform, "1:30", 52, UITheme.Cream, UITheme.Display);
            UITheme.Place(hudTime.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(0f, 66f));
            Image timerBarBg = UITheme.NewImage("bar bg", timerPanel.transform, UITheme.LineSprite, UITheme.SliderTrack);
            UITheme.Place(timerBarBg.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(-28f, 3f));
            hudTimerFill = UITheme.NewImage("bar fill", timerBarBg.transform, UITheme.LineSprite, UITheme.Primary);
            UITheme.Stretch(hudTimerFill.rectTransform);
            hudTimerFill.type = Image.Type.Filled;
            hudTimerFill.fillMethod = Image.FillMethod.Horizontal;
            hudTimerFill.fillOrigin = 0;

            // pause
            Button pause = UITheme.NewButton("pause", hudScreen.transform, "II", 20, new Vector2(58f, 58f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(pause.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -28f), new Vector2(58f, 58f));
            pause.onClick.AddListener(() => OnPause?.Invoke());

            // blend
            hudBlendPanel = UITheme.NewImage("blend panel", hudScreen.transform, UITheme.PanelSprite, UITheme.PanelDeep).gameObject;
            Image blendBg = hudBlendPanel.GetComponent<Image>();
            blendBg.type = Image.Type.Sliced;
            UITheme.Place(blendBg.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -112f), new Vector2(330f, 92f));
            Image blendEdge = UITheme.NewImage("edge", hudBlendPanel.transform, UITheme.PanelSprite, UITheme.Edge);
            UITheme.Stretch(blendEdge.rectTransform, -1f, -1f, -1f, -1f);
            blendEdge.type = Image.Type.Sliced;
            blendEdge.fillCenter = false;
            blendEdge.transform.SetAsFirstSibling();

            Text blendLabel = UITheme.NewText("label", hudBlendPanel.transform, "B L E N D", 13, UITheme.Primary, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(blendLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -12f), new Vector2(160f, 20f));
            hudBlendText = UITheme.NewText("value", hudBlendPanel.transform, "0%", 34, UITheme.Cream, UITheme.Display, TextAnchor.UpperRight);
            UITheme.Place(hudBlendText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-58f, -6f), new Vector2(120f, 40f));
            hudBlendSwatch = UITheme.NewImage("swatch", hudBlendPanel.transform, UITheme.PanelSoftSprite, UITheme.Cream);
            UITheme.Place(hudBlendSwatch.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -12f), new Vector2(26f, 26f));

            Image blendBarBg = UITheme.NewImage("bar bg", hudBlendPanel.transform, UITheme.LineSprite, UITheme.SliderTrack);
            UITheme.Place(blendBarBg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(20f, 18f), new Vector2(290f, 8f));
            hudBlendFill = UITheme.NewImage("bar fill", blendBarBg.transform, UITheme.LineSprite, UITheme.Emerald);
            UITheme.Stretch(hudBlendFill.rectTransform);
            hudBlendFill.type = Image.Type.Filled;
            hudBlendFill.fillMethod = Image.FillMethod.Horizontal;
            hudBlendFill.fillOrigin = 0;
            hudBlendFill.fillAmount = 0f;

            // detection
            hudDetection = UITheme.NewImage("detection", hudScreen.transform, null, Color.clear).gameObject;
            RectTransform detectionRect = hudDetection.GetComponent<RectTransform>();
            UITheme.Place(detectionRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -132f), new Vector2(300f, 26f));
            Text detectionLabel = UITheme.NewText("label", hudDetection.transform, "D E T E C T I O N", 11, new Color(UITheme.Crimson.r, UITheme.Crimson.g, UITheme.Crimson.b, 0.9f), UITheme.BodyBold);
            UITheme.Place(detectionLabel.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 16f));
            Image detBg = UITheme.NewImage("bar bg", hudDetection.transform, UITheme.LineSprite, new Color(0.2f, 0.1f, 0.09f, 0.9f));
            UITheme.Place(detBg.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 2f), new Vector2(0f, 5f));
            hudDetectionFill = UITheme.NewImage("bar fill", detBg.transform, UITheme.LineSprite, UITheme.Crimson);
            UITheme.Stretch(hudDetectionFill.rectTransform);
            hudDetectionFill.type = Image.Type.Filled;
            hudDetectionFill.fillMethod = Image.FillMethod.Horizontal;
            hudDetectionFill.fillOrigin = 0;
            hudDetectionFill.fillAmount = 0f;

            // hunter crosshair: a ring, four ticks and a centre dot that tighten when aiming
            hudCrosshair = UITheme.NewImage("crosshair", canvas.transform, null, Color.clear).gameObject;
            RectTransform crossRect = hudCrosshair.GetComponent<RectTransform>();
            UITheme.Place(crossRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 220f));
            crosshairRing = UITheme.NewImage("ring", hudCrosshair.transform, UITheme.RingSprite, new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, 0.35f));
            UITheme.Place(crosshairRing.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(74f, 74f));
            crosshairTicks[0] = UITheme.NewImage("tick top", hudCrosshair.transform, UITheme.LineSprite, UITheme.Cream).rectTransform;
            UITheme.Place(crosshairTicks[0], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 18f), new Vector2(2f, 14f));
            crosshairTicks[1] = UITheme.NewImage("tick bottom", hudCrosshair.transform, UITheme.LineSprite, UITheme.Cream).rectTransform;
            UITheme.Place(crosshairTicks[1], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(2f, 14f));
            crosshairTicks[2] = UITheme.NewImage("tick left", hudCrosshair.transform, UITheme.LineSprite, UITheme.Cream).rectTransform;
            UITheme.Place(crosshairTicks[2], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-18f, 0f), new Vector2(14f, 2f));
            crosshairTicks[3] = UITheme.NewImage("tick right", hudCrosshair.transform, UITheme.LineSprite, UITheme.Cream).rectTransform;
            UITheme.Place(crosshairTicks[3], new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(18f, 0f), new Vector2(14f, 2f));
            crosshairDot = UITheme.NewImage("dot", hudCrosshair.transform, UITheme.CircleSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.95f));
            UITheme.Place(crosshairDot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(5f, 5f));
            for (int i = 0; i < crosshairTicks.Length; i++)
            {
                Outline outline = crosshairTicks[i].gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.65f);
                outline.effectDistance = new Vector2(1.4f, -1.4f);
            }
            Outline dotOutline = crosshairDot.gameObject.AddComponent<Outline>();
            dotOutline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            dotOutline.effectDistance = new Vector2(1.4f, -1.4f);

            hitMarkerRoot = UITheme.NewImage("hit marker", hudCrosshair.transform, null, Color.clear).gameObject;
            RectTransform markerRect = hitMarkerRoot.GetComponent<RectTransform>();
            UITheme.Place(markerRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 80f));
            for (int i = 0; i < 4; i++)
            {
                Image tick = UITheme.NewImage("mark " + i, hitMarkerRoot.transform, UITheme.LineSprite, UITheme.Crimson);
                float sign = i < 2 ? 1f : -1f;
                float a = i % 2 == 0 ? 45f : -45f;
                UITheme.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(sign * 13f, (i % 2 == 0 ? 13f : -13f)), new Vector2(3f, 16f));
                tick.rectTransform.localRotation = Quaternion.Euler(0f, 0f, a);
                hitMarkerImages[i] = tick;
            }
            hitMarkerRoot.SetActive(false);
            hudCrosshair.SetActive(false);

            // objective
            Image objectiveChip = UITheme.NewImage("objective chip", hudScreen.transform, UITheme.PanelSoftSprite, new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.58f));
            UITheme.Place(objectiveChip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(930f, 46f));
            objectiveChip.raycastTarget = false;
            Image objectiveAccent = UITheme.NewImage("objective accent", objectiveChip.transform, UITheme.LineSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.36f));
            UITheme.Place(objectiveAccent.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(4f, 0f), new Vector2(3f, -18f));
            hudObjective = UITheme.NewText("objective", objectiveChip.transform, "", 17, new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, 0.86f), UITheme.Body);
            UITheme.Place(hudObjective.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-34f, 0f));
            hudObjective.raycastTarget = false;

            // joystick
            hudJoystick = UITheme.NewImage("joystick", hudScreen.transform, UITheme.SoftCircleSprite, new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, 0.045f)).gameObject;
            hudJoystickRect = hudJoystick.GetComponent<RectTransform>();
            UITheme.Place(hudJoystickRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(190f, 190f), new Vector2(210f, 210f));
            Image joystickRing = UITheme.NewImage("outer ring", hudJoystick.transform, UITheme.RingSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.32f));
            UITheme.Stretch(joystickRing.rectTransform, 5f, 5f, 5f, 5f);
            for (int i = 0; i < 4; i++)
            {
                Image tick = UITheme.NewImage("direction tick " + i, hudJoystick.transform, UITheme.CircleSprite, new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, 0.24f));
                Vector2 dir = i == 0 ? new Vector2(0f, 72f) : i == 1 ? new Vector2(0f, -72f) : i == 2 ? new Vector2(72f, 0f) : new Vector2(-72f, 0f);
                UITheme.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), dir, new Vector2(7f, 7f));
            }
            Image knobShadow = UITheme.NewImage("knob shadow", hudJoystick.transform, UITheme.SoftCircleSprite, new Color(0f, 0f, 0f, 0.24f));
            UITheme.Place(knobShadow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(78f, 78f));
            Image knob = UITheme.NewImage("knob", hudJoystick.transform, UITheme.SoftCircleSprite, new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, 0.18f));
            hudJoystickKnob = knob.rectTransform;
            UITheme.Place(hudJoystickKnob, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
            Image knobRing = UITheme.NewImage("knob ring", knob.transform, UITheme.RingSprite, new Color(UITheme.PrimaryBright.r, UITheme.PrimaryBright.g, UITheme.PrimaryBright.b, 0.34f));
            UITheme.Stretch(knobRing.rectTransform, -1f, -1f, -1f, -1f);

            // hider controls
            hudHiderControls = UITheme.NewImage("hider controls", hudScreen.transform, null, Color.clear).gameObject;
            RectTransform hiderRect = hudHiderControls.GetComponent<RectTransform>();
            UITheme.Place(hiderRect, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 36f), new Vector2(220f, 260f));

            Button crouch = UITheme.NewButton("crouch", hudHiderControls.transform, "CROUCH", 17, new Vector2(190f, 58f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(crouch.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 8f), new Vector2(190f, 58f));
            crouch.onClick.AddListener(() => OnCrouch?.Invoke());
            hudCrouchLabel = crouch.GetComponentInChildren<Text>();

            Button pose = UITheme.NewButton("pose", hudHiderControls.transform, "POSE", 17, new Vector2(190f, 58f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(pose.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 78f), new Vector2(190f, 58f));
            pose.onClick.AddListener(() => OnPoseOpen?.Invoke());
            hudPoseLabel = pose.GetComponentInChildren<Text>();

            Button paint = UITheme.NewButton("paint", hudHiderControls.transform, "PAINT  STUDIO", 17, new Vector2(190f, 58f), UITheme.Primary, UITheme.Ink, Color.clear);
            UITheme.Place(paint.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-8f, 148f), new Vector2(190f, 58f));
            paint.onClick.AddListener(() => OnPaintOpen?.Invoke());
            hudPaintButton = paint.gameObject;

            // hunter controls
            hudHunterControls = UITheme.NewImage("hunter controls", hudScreen.transform, null, Color.clear).gameObject;
            RectTransform hunterRect = hudHunterControls.GetComponent<RectTransform>();
            UITheme.Stretch(hunterRect);

            Button fire = UITheme.NewButton("fire", hudHunterControls.transform, "FIRE", 22, new Vector2(126f, 126f), new Color(0.42f, 0.12f, 0.11f, 0.92f), UITheme.Cream, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.55f));
            UITheme.Place(fire.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-64f, 64f), new Vector2(126f, 126f));
            Image fireImage = fire.GetComponent<Image>();
            fireImage.sprite = UITheme.CircleSprite;
            fireImage.type = Image.Type.Simple;
            Image fireRing = UITheme.NewImage("ring", fire.transform, UITheme.RingSprite, new Color(1f, 0.62f, 0.52f, 0.45f));
            UITheme.Stretch(fireRing.rectTransform, -3f, -3f, -3f, -3f);
            fire.onClick.AddListener(() => OnFire?.Invoke());

            Button aim = UITheme.NewButton("aim", hudHunterControls.transform, "AIM", 17, new Vector2(96f, 96f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(aim.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-214f, 78f), new Vector2(96f, 96f));
            Image aimImage = aim.GetComponent<Image>();
            aimImage.sprite = UITheme.CircleSprite;
            aimImage.type = Image.Type.Simple;
            Image aimRing = UITheme.NewImage("ring", aim.transform, UITheme.RingSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.38f));
            UITheme.Stretch(aimRing.rectTransform, -3f, -3f, -3f, -3f);
            aim.onClick.AddListener(() => OnAim?.Invoke(!aimHeld));
            aimButton = aim;
            aimLabel = aim.GetComponentInChildren<Text>();

            Button reload = UITheme.NewButton("reload", hudHunterControls.transform, "RELOAD", 15, new Vector2(96f, 96f), UITheme.ButtonGhost, UITheme.Cream, Color.clear);
            UITheme.Place(reload.GetComponent<RectTransform>(), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-64f, 206f), new Vector2(96f, 96f));
            Image reloadImage = reload.GetComponent<Image>();
            reloadImage.sprite = UITheme.CircleSprite;
            reloadImage.type = Image.Type.Simple;
            Image reloadRing = UITheme.NewImage("ring", reload.transform, UITheme.RingSprite, new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, 0.28f));
            UITheme.Stretch(reloadRing.rectTransform, -3f, -3f, -3f, -3f);
            reload.onClick.AddListener(() => OnReload?.Invoke());
            hudReloadButton = reload.gameObject;

            // ammo panel
            hudAmmoPanel = UITheme.NewImage("ammo panel", hudScreen.transform, UITheme.PanelSprite, UITheme.PanelDeep).gameObject;
            Image ammoBg = hudAmmoPanel.GetComponent<Image>();
            ammoBg.type = Image.Type.Sliced;
            UITheme.Place(ammoBg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-34f, -100f), new Vector2(230f, 108f));
            Text ammoLabel = UITheme.NewText("label", hudAmmoPanel.transform, "R I F L E", 12, UITheme.Primary, UITheme.BodyBold, TextAnchor.UpperLeft);
            UITheme.Place(ammoLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(120f, 18f));
            hudAmmoText = UITheme.NewText("ammo", hudAmmoPanel.transform, "6 / 6", 28, UITheme.Cream, UITheme.Display, TextAnchor.UpperRight);
            UITheme.Place(hudAmmoText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -6f), new Vector2(100f, 32f));
            for (int i = 0; i < 6; i++)
            {
                ammoPips[i] = UITheme.NewImage("pip" + i, hudAmmoPanel.transform, UITheme.SliderTrackSprite, UITheme.Primary);
                UITheme.Place(ammoPips[i].rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(18f + i * 33f, 14f), new Vector2(26f, 10f));
                ammoPips[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            }
            hudHidersText = UITheme.NewText("hiders", hudAmmoPanel.transform, "3 HIDERS REMAIN", 12, UITheme.Muted, UITheme.BodyBold, TextAnchor.LowerLeft);
            UITheme.Place(hudHidersText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(18f, 30f), new Vector2(180f, 18f));

            // toast
            toastObject = UITheme.NewImage("toast", hudScreen.transform, UITheme.PanelSprite, UITheme.PanelDeep).gameObject;
            Image toastBg = toastObject.GetComponent<Image>();
            toastBg.type = Image.Type.Sliced;
            UITheme.Place(toastBg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -212f), new Vector2(620f, 52f));
            toastText = UITheme.NewText("text", toastObject.transform, "", 18, UITheme.Cream, UITheme.BodyBold);
            UITheme.Stretch(toastText.rectTransform, 20f, 20f, 4f, 4f);
            toastObject.SetActive(false);

            UpdateRoleControls();
        }

        private Button aimButton;
        private Text aimLabel;
        private bool aimHeld;

        private void UpdateRoleControls()
        {
            if (hudHiderControls == null) return;
            bool hider = Role == PlayerRole.Hider;
            hudHiderControls.SetActive(hider);
            hudHunterControls.SetActive(!hider);
            hudBlendPanel.SetActive(hider);
            hudAmmoPanel.SetActive(!hider);
            bool inRound = State == GameState.Prep || State == GameState.Hunt;
            if (hudCrosshair != null) hudCrosshair.SetActive(!hider && inRound);
        }

        public void SetPhase(string phase, float time, float total)
        {
            if (hudPhase == null) return;
            hudPhase.text = phase.ToUpperInvariant();
            hudTime.text = MathX.FormatTime(time);
            float urgency = time < 15f ? Mathf.Clamp01((15f - time) / 10f) : 0f;
            hudTime.color = Color.Lerp(UITheme.Cream, UITheme.Crimson, Mathf.Clamp01(urgency * 1.6f));
            hudTime.rectTransform.localScale = Vector3.one * (1f + urgency * (0.018f + Mathf.Sin(Time.unscaledTime * 8.5f) * 0.018f));
            if (hudTimerFill != null)
            {
                hudTimerFill.fillAmount = total > 0f ? Mathf.Clamp01(time / total) : 0f;
                hudTimerFill.color = Color.Lerp(UITheme.Primary, UITheme.Crimson, urgency);
            }
        }

        public void SetMapName(string name)
        {
            if (hudMap != null) hudMap.text = name.ToUpperInvariant();
        }

        public void SetRoom(string room)
        {
            if (hudRoom != null) hudRoom.text = room.ToUpperInvariant();
        }

        public void SetObjective(string text)
        {
            if (hudObjective != null) hudObjective.text = text;
        }

        public void SetBlend(float value, Color swatch)
        {
            if (hudBlendText == null) return;
            float v = Mathf.Clamp01(value);
            hudBlendText.text = Mathf.RoundToInt(v * 100f) + "%";
            hudBlendFill.fillAmount = v;
            hudBlendFill.color = Color.Lerp(UITheme.Crimson, UITheme.Emerald, v);
            hudBlendSwatch.color = swatch;
        }

        public void SetDetection(float value)
        {
            if (hudDetectionFill == null) return;
            hudDetectionFill.fillAmount = Mathf.Clamp01(value);
            hudDetection.SetActive(value > 0.02f);
        }

        public void SetDanger(float value)
        {
            danger = Mathf.Clamp01(value);
            if (hudVignette != null) hudVignette.color = new Color(1f, 1f, 1f, danger * 0.65f);
        }

        public void SetPose(PoseName pose)
        {
            currentPose = pose;
            if (hudPoseLabel != null) hudPoseLabel.text = Poses.Label(pose);
            if (hudCrouchLabel != null)
            {
                hudCrouchLabel.text = pose == PoseName.Stand ? "CROUCH" : pose == PoseName.Crouch ? "STAND" : Poses.Label(pose);
            }
            UpdatePoseButtons();
        }

        public void SetPaintAvailable(bool available)
        {
            if (hudPaintButton != null) hudPaintButton.SetActive(available && Role == PlayerRole.Hider);
        }

        public void SetAmmo(int ammo, int max, bool reloading)
        {
            if (hudAmmoText == null) return;
            bool unlimited = ammo < 0 || max < 0;
            if (hudReloadButton != null) hudReloadButton.SetActive(!unlimited);
            hudAmmoText.text = unlimited ? "∞" : reloading ? "RELOADING" : ammo + " / " + max;
            for (int i = 0; i < ammoPips.Length; i++)
            {
                ammoPips[i].color = unlimited || i < ammo ? UITheme.Primary : new Color(0.18f, 0.25f, 0.35f, 0.8f);
            }
        }

        public void SetHiders(int remaining)
        {
            if (hudHidersText != null) hudHidersText.text = remaining + (remaining == 1 ? " HIDER REMAINS" : " HIDERS REMAIN");
        }

        public void SetAiming(bool aiming)
        {
            aimHeld = aiming;
            crosshairTarget = aiming ? 0f : 1f;
            if (aimLabel != null) aimLabel.text = aiming ? "AIMING" : "AIM";
            if (aimButton != null)
            {
                Image img = aimButton.GetComponent<Image>();
                img.color = aiming ? new Color(UITheme.Violet.r, UITheme.Violet.g, UITheme.Violet.b, 0.95f) : UITheme.ButtonGhost;
            }
        }

        public void HitMarker()
        {
            if (hitMarkerRoot == null) return;
            hitMarkerTime = 0.24f;
            hitMarkerRoot.SetActive(true);
        }

        public void DebugClickAim()
        {
            if (aimButton != null) aimButton.onClick.Invoke();
        }

        public void DebugDumpButtons()
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                Button button = t.GetComponent<Button>();
                if (button == null) continue;
                RectTransform rect = t.GetComponent<RectTransform>();
                Vector3[] corners = new Vector3[4];
                rect.GetWorldCorners(corners);
                Debug.Log("[ChromaHide] BTN " + t.name + " active=" + t.gameObject.activeInHierarchy +
                    " interactable=" + button.interactable +
                    " raycast=" + (button.targetGraphic != null && button.targetGraphic.raycastTarget) +
                    " min=" + corners[0] + " max=" + corners[2]);
            }
        }

        private void UpdateCrosshair(float dt)
        {
            if (hudCrosshair == null || !hudCrosshair.activeSelf) return;
            crosshairSpread = Mathf.Lerp(crosshairSpread, crosshairTarget, 1f - Mathf.Exp(-13f * dt));
            float off = Mathf.Lerp(8f, 25f, crosshairSpread);
            crosshairTicks[0].anchoredPosition = new Vector2(0f, off);
            crosshairTicks[1].anchoredPosition = new Vector2(0f, -off);
            crosshairTicks[2].anchoredPosition = new Vector2(-off, 0f);
            crosshairTicks[3].anchoredPosition = new Vector2(off, 0f);
            float tickAlpha = Mathf.Lerp(0.95f, 0.62f, crosshairSpread);
            Color tickColor = new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, tickAlpha);
            for (int i = 0; i < crosshairTicks.Length; i++)
            {
                Image image = crosshairTicks[i].GetComponent<Image>();
                if (image != null) image.color = tickColor;
            }
            crosshairRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.72f, 1.06f, crosshairSpread);
            crosshairRing.color = new Color(UITheme.Cream.r, UITheme.Cream.g, UITheme.Cream.b, Mathf.Lerp(0.6f, 0.28f, crosshairSpread));
            crosshairDot.color = new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, Mathf.Lerp(1f, 0.7f, crosshairSpread));

            if (hitMarkerTime > 0f)
            {
                hitMarkerTime -= dt;
                float t = Mathf.Clamp01(hitMarkerTime / 0.24f);
                float alpha = t * t;
                for (int i = 0; i < hitMarkerImages.Length; i++)
                {
                    Image image = hitMarkerImages[i];
                    if (image != null) image.color = new Color(UITheme.Crimson.r, UITheme.Crimson.g, UITheme.Crimson.b, alpha);
                }
                hitMarkerRoot.transform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, 1f - t);
                if (hitMarkerTime <= 0f) hitMarkerRoot.SetActive(false);
            }
        }

        private void UpdateHudLive()
        {
            if (Touch == null || hudJoystickRect == null) return;
            if (State != GameState.Prep && State != GameState.Hunt) return;
            bool show = Role == PlayerRole.Hider || Role == PlayerRole.Hunter;
            hudJoystick.SetActive(show);
            if (!show) return;
            UpdateCrosshair(Time.unscaledDeltaTime);
            if (Touch.JoystickVisible)
            {
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(content, Touch.JoystickCenter, null, out Vector2 local))
                {
                    hudJoystickRect.anchoredPosition = local + content.rect.size * 0.5f;
                }
                hudJoystickRect.sizeDelta = Vector2.one * (Touch.JoystickRadius * 2f / Mathf.Max(0.001f, canvas.scaleFactor));
                hudJoystickKnob.anchoredPosition = Touch.Move * (Touch.JoystickRadius / Mathf.Max(0.001f, canvas.scaleFactor));
            }
            else
            {
                hudJoystickRect.anchoredPosition = new Vector2(190f, 190f);
                hudJoystickRect.sizeDelta = new Vector2(210f, 210f);
                hudJoystickKnob.anchoredPosition = Vector2.zero;
            }
        }
    }
}
