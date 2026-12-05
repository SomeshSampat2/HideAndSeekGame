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
        private UIBar hudTimerBar;
        private UIBar hudBlendBar;
        private UIBar hudDetectionBar;
        private Image hudBlendSwatch;
        private Image hudVignette;
        private CandyButton hudCrouchCandy;
        private CandyButton hudPoseCandy;
        private CandyButton aimCandy;
        private GameObject hudBlendPanel;
        private GameObject hudHiderControls;
        private GameObject hudHunterControls;
        private GameObject hudPaintButton;
        private GameObject hudReloadButton;
        private GameObject hudAmmoPanel;
        private GameObject hudDetection;
        private GameObject hudJoystick;
        private GameObject hudObjectivePill;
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
        private Button aimButton;
        private bool aimHeld;

        private static readonly Color HudStroke = new Color(0.1f, 0.05f, 0.33f, 1f);

        private void BuildHud()
        {
            hudScreen = MakeScreen("HUD");

            hudVignette = UITheme.NewImage("vignette", hudScreen.transform, UISprites.Vignette(), new Color(0.95f, 0.15f, 0.3f, 0f));
            UITheme.Stretch(hudVignette.rectTransform);

            RectTransform room = UITheme.NewGlass("room", hudScreen.transform, new Vector2(570f, 114f), 57f, 0.84f);
            UITheme.At(room, TextAnchor.UpperLeft, 32f, 26f, 570f, 114f);
            Image roomBadge = UITheme.NewImage("badge", room, UISprites.Circle(), UITheme.Aqua);
            UITheme.At(roomBadge.rectTransform, TextAnchor.MiddleLeft, 18f, 0f, 78f, 78f);
            UITheme.AddStroke(roomBadge, UITheme.Teal.Deep, 4f, Color.clear, Vector2.zero, 10);
            Image roomIcon = UITheme.NewImage("icon", roomBadge.transform, UISprites.Icon(UIIcon.Sparkle), Color.white);
            UITheme.At(roomIcon.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 46f, 46f);
            hudMap = UITheme.Caption("map kicker", room, "THE GRAND MANSION", 24, UITheme.Sun, TextAnchor.MiddleLeft);
            UITheme.At(hudMap.rectTransform, TextAnchor.UpperLeft, 116f, 16f, 430f, 30f);
            hudRoom = UITheme.Heading("room", room, "THE GRAND BALLROOM", 41, Color.white, HudStroke, TextAnchor.MiddleLeft, 3f, false);
            UITheme.At(hudRoom.rectTransform, TextAnchor.UpperLeft, 116f, 44f, 430f, 54f);
            PopIn(room, 0f, new Vector2(-80f, 0f), 0.5f, 0.85f);

            RectTransform timer = UITheme.NewGlass("timer panel", hudScreen.transform, new Vector2(380f, 156f), 60f, 0.86f);
            UITheme.At(timer, TextAnchor.UpperCenter, 0f, 24f, 380f, 156f);
            hudPhase = UITheme.Caption("phase", timer, "PREPARATION", 26, UITheme.Sun, TextAnchor.MiddleCenter);
            UITheme.At(hudPhase.rectTransform, TextAnchor.UpperCenter, 0f, 12f, 340f, 32f);
            hudTime = UITheme.Heading("time", timer, "1:30", 90, Color.white, HudStroke, TextAnchor.MiddleCenter, 6f, true);
            UITheme.At(hudTime.rectTransform, TextAnchor.UpperCenter, 0f, 36f, 340f, 100f);
            hudTimerBar = UIBar.Create("bar", timer, new Vector2(310f, 18f), UITheme.Yellow, new Color(0.08f, 0.03f, 0.3f, 0.7f));
            UITheme.At(hudTimerBar, TextAnchor.LowerCenter, 0f, 14f, 310f, 18f);
            PopIn(timer, 0.05f, new Vector2(0f, 80f), 0.55f, 0.85f);

            Button pause = UITheme.NewRoundButton("pause", hudScreen.transform, UIIcon.Pause, 104f, UITheme.Dark);
            UITheme.At(pause.GetComponent<RectTransform>(), TextAnchor.UpperRight, 34f, 30f, 104f, 104f);
            pause.onClick.AddListener(() => OnPause?.Invoke());

            RectTransform blend = UITheme.NewGlass("blend panel", hudScreen.transform, new Vector2(570f, 128f), 48f, 0.84f);
            UITheme.At(blend, TextAnchor.UpperLeft, 32f, 156f, 570f, 128f);
            hudBlendPanel = blend.gameObject;
            Text blendLabel = UITheme.Caption("label", blend, "BLEND", 25, UITheme.Sun, TextAnchor.MiddleLeft);
            UITheme.At(blendLabel.rectTransform, TextAnchor.UpperLeft, 30f, 14f, 200f, 30f);
            hudBlendText = UITheme.Heading("value", blend, "0%", 56, Color.white, HudStroke, TextAnchor.MiddleRight, 4f, false);
            UITheme.At(hudBlendText.rectTransform, TextAnchor.UpperRight, 108f, 6f, 200f, 64f);
            Image swatchRing = UITheme.NewImage("swatch ring", blend, UISprites.Circle(), Color.white);
            UITheme.At(swatchRing.rectTransform, TextAnchor.UpperRight, 28f, 14f, 58f, 58f);
            hudBlendSwatch = UITheme.NewImage("swatch", swatchRing.transform, UISprites.Circle(), Color.white);
            UITheme.Stretch(hudBlendSwatch.rectTransform, 5f, 5f, 5f, 5f);
            hudBlendBar = UIBar.Create("bar", blend, new Vector2(510f, 30f), UITheme.Green, new Color(0.08f, 0.03f, 0.3f, 0.7f));
            UITheme.At(hudBlendBar, TextAnchor.LowerLeft, 30f, 20f, 510f, 30f);
            hudBlendBar.Set(0f, true);
            PopIn(blend, 0.1f, new Vector2(-80f, 0f), 0.5f, 0.85f);

            RectTransform detectWrap = UITheme.NewRect("detection", hudScreen.transform);
            UITheme.At(detectWrap, TextAnchor.UpperCenter, 0f, 192f, 560f, 82f);
            hudDetection = detectWrap.gameObject;
            UIIdle detectPulse = detectWrap.gameObject.AddComponent<UIIdle>();
            detectPulse.ScaleAmount = 0.035f;
            detectPulse.Speed = 1.7f;
            RectTransform detect = UITheme.NewGlass("pill", detectWrap, new Vector2(560f, 82f), 41f, 0.9f);
            UITheme.Stretch(detect);
            Image eye = UITheme.NewImage("eye", detect, UISprites.Icon(UIIcon.Eye), UITheme.Cherry);
            UITheme.At(eye.rectTransform, TextAnchor.MiddleLeft, 22f, 0f, 52f, 52f);
            Text detectLabel = UITheme.Caption("label", detect, "SPOTTED?", 26, MathX.Hex("#FF9FB1"), TextAnchor.MiddleLeft);
            UITheme.At(detectLabel.rectTransform, TextAnchor.MiddleLeft, 86f, 0f, 190f, 40f);
            hudDetectionBar = UIBar.Create("bar", detect, new Vector2(262f, 26f), UITheme.Red, new Color(0.08f, 0.03f, 0.3f, 0.7f));
            UITheme.At(hudDetectionBar, TextAnchor.MiddleRight, 26f, 0f, 262f, 26f);
            hudDetection.SetActive(false);

            BuildCrosshair();

            RectTransform objective = UITheme.NewGlass("objective", hudScreen.transform, new Vector2(1180f, 86f), 43f, 0.78f);
            UITheme.At(objective, TextAnchor.LowerCenter, 0f, 30f, 1180f, 86f);
            hudObjectivePill = objective.gameObject;
            hudObjective = UITheme.Caption("text", objective, "", 29, Color.white, TextAnchor.MiddleCenter);
            UITheme.Stretch(hudObjective.rectTransform, 36f, 36f, 0f, 3f);
            PopIn(objective, 0.2f, new Vector2(0f, -60f), 0.5f, 0.9f);

            BuildJoystick();
            BuildHiderControls();
            BuildHunterControls();
            BuildAmmoPanel();

            UpdateRoleControls();
        }

        private void BuildJoystick()
        {
            hudJoystick = UITheme.NewImage("joystick", hudScreen.transform, UISprites.SoftCircle(), new Color(1f, 1f, 1f, 0.16f)).gameObject;
            hudJoystickRect = hudJoystick.GetComponent<RectTransform>();
            UITheme.Place(hudJoystickRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0.5f, 0.5f), new Vector2(200f, 200f), new Vector2(230f, 230f));
            Image ring = UITheme.NewImage("outer ring", hudJoystick.transform, UISprites.Ring(6f), new Color(1f, 1f, 1f, 0.6f));
            UITheme.Stretch(ring.rectTransform, 6f, 6f, 6f, 6f);
            for (int i = 0; i < 4; i++)
            {
                Image tick = UITheme.NewImage("direction tick " + i, hudJoystick.transform, UISprites.Circle(), new Color(1f, 1f, 1f, 0.6f));
                Vector2 dir = i == 0 ? new Vector2(0f, 82f) : i == 1 ? new Vector2(0f, -82f) : i == 2 ? new Vector2(82f, 0f) : new Vector2(-82f, 0f);
                UITheme.Place(tick.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), dir, new Vector2(12f, 12f));
            }
            Image knobShadow = UITheme.NewImage("knob shadow", hudJoystick.transform, UISprites.SoftCircle(), new Color(0.08f, 0.02f, 0.3f, 0.4f));
            UITheme.At(knobShadow.rectTransform, TextAnchor.MiddleCenter, 0f, -6f, 130f, 130f);
            Image knobRim = UITheme.NewImage("knob", hudJoystick.transform, UISprites.Circle(), UITheme.Purple.Deep);
            hudJoystickKnob = knobRim.rectTransform;
            UITheme.At(hudJoystickKnob, TextAnchor.MiddleCenter, 0f, 0f, 96f, 96f);
            Image knobFace = UITheme.NewImage("face", knobRim.transform, UISprites.Circle(), Color.white);
            UITheme.Stretch(knobFace.rectTransform, 6f, 6f, 6f, 6f);
            knobFace.gameObject.AddComponent<UIGradient>().Set(UITheme.Purple.Top, UITheme.Purple.Bottom);
            Image knobGloss = UITheme.NewImage("gloss", knobRim.transform, UISprites.Circle(), new Color(1f, 1f, 1f, 0.5f));
            UITheme.At(knobGloss.rectTransform, TextAnchor.UpperCenter, 0f, 12f, 52f, 26f);
        }

        private void BuildHiderControls()
        {
            RectTransform container = UITheme.NewRect("hider controls", hudScreen.transform);
            UITheme.Stretch(container);
            hudHiderControls = container.gameObject;

            RectTransform paintWrap = Wrap("paint wrap", container, TextAnchor.LowerRight, 70f, 100f, 164f, 164f);
            UIIdle pulse = paintWrap.gameObject.AddComponent<UIIdle>();
            pulse.ScaleAmount = 0.03f;
            pulse.Speed = 0.7f;
            Button paint = UITheme.NewRoundButton("paint", paintWrap, UIIcon.Brush, 164f, UITheme.Pink, "PAINT", true);
            Fit(paint);
            paint.onClick.AddListener(() => OnPaintOpen?.Invoke());
            hudPaintButton = paintWrap.gameObject;

            Button pose = UITheme.NewRoundButton("pose", container, UIIcon.Stand, 116f, UITheme.Orange, "STAND");
            UITheme.At(pose.GetComponent<RectTransform>(), TextAnchor.LowerRight, 270f, 104f, 116f, 116f);
            pose.onClick.AddListener(() => OnPoseOpen?.Invoke());
            hudPoseCandy = pose.GetComponent<CandyButton>();

            Button crouch = UITheme.NewRoundButton("crouch", container, UIIcon.Crouch, 116f, UITheme.Blue, "CROUCH");
            UITheme.At(crouch.GetComponent<RectTransform>(), TextAnchor.LowerRight, 94f, 352f, 116f, 116f);
            crouch.onClick.AddListener(() => OnCrouch?.Invoke());
            hudCrouchCandy = crouch.GetComponent<CandyButton>();
        }

        private void BuildHunterControls()
        {
            RectTransform container = UITheme.NewRect("hunter controls", hudScreen.transform);
            UITheme.Stretch(container);
            hudHunterControls = container.gameObject;

            Button fire = UITheme.NewRoundButton("fire", container, UIIcon.Crosshair, 176f, UITheme.Red, "FIRE", true);
            UITheme.At(fire.GetComponent<RectTransform>(), TextAnchor.LowerRight, 70f, 104f, 176f, 176f);
            fire.onClick.AddListener(() => OnFire?.Invoke());

            Button aim = UITheme.NewRoundButton("aim", container, UIIcon.Eye, 116f, UITheme.Purple, "AIM");
            UITheme.At(aim.GetComponent<RectTransform>(), TextAnchor.LowerRight, 292f, 116f, 116f, 116f);
            aim.onClick.AddListener(() => OnAim?.Invoke(!aimHeld));
            aimButton = aim;
            aimCandy = aim.GetComponent<CandyButton>();

            Button reload = UITheme.NewRoundButton("reload", container, UIIcon.Reload, 116f, UITheme.Blue, "RELOAD");
            UITheme.At(reload.GetComponent<RectTransform>(), TextAnchor.LowerRight, 98f, 356f, 116f, 116f);
            reload.onClick.AddListener(() => OnReload?.Invoke());
            hudReloadButton = reload.gameObject;
        }

        private void BuildAmmoPanel()
        {
            RectTransform ammo = UITheme.NewGlass("ammo panel", hudScreen.transform, new Vector2(380f, 184f), 52f, 0.84f);
            UITheme.At(ammo, TextAnchor.UpperRight, 34f, 156f, 380f, 184f);
            hudAmmoPanel = ammo.gameObject;
            Text label = UITheme.Caption("label", ammo, "RIFLE", 25, UITheme.Sun, TextAnchor.MiddleLeft);
            UITheme.At(label.rectTransform, TextAnchor.UpperLeft, 30f, 14f, 160f, 30f);
            hudAmmoText = UITheme.Heading("ammo", ammo, "6 / 6", 62, Color.white, HudStroke, TextAnchor.MiddleRight, 4f, false);
            UITheme.At(hudAmmoText.rectTransform, TextAnchor.UpperRight, 28f, 6f, 260f, 70f);
            for (int i = 0; i < 6; i++)
            {
                ammoPips[i] = UITheme.NewRounded("pip" + i, ammo, 8f, UITheme.Sun);
                UITheme.At(ammoPips[i].rectTransform, TextAnchor.UpperLeft, 30f + i * 55f, 90f, 44f, 20f);
                ammoPips[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -8f);
            }
            hudHidersText = UITheme.Caption("hiders", ammo, "3 HIDERS REMAIN", 25, Color.white, TextAnchor.MiddleLeft);
            UITheme.At(hudHidersText.rectTransform, TextAnchor.LowerLeft, 30f, 18f, 330f, 34f);
        }

        private void BuildCrosshair()
        {
            hudCrosshair = UITheme.NewImage("crosshair", canvas.transform, null, Color.clear).gameObject;
            RectTransform crossRect = hudCrosshair.GetComponent<RectTransform>();
            UITheme.Place(crossRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 240f));
            crosshairRing = UITheme.NewImage("ring", hudCrosshair.transform, UISprites.Ring(5f), new Color(1f, 1f, 1f, 0.55f));
            UITheme.At(crosshairRing.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 84f, 84f);
            Vector2[] positions = { new Vector2(0f, 20f), new Vector2(0f, -20f), new Vector2(-20f, 0f), new Vector2(20f, 0f) };
            Vector2[] sizes = { new Vector2(5f, 18f), new Vector2(5f, 18f), new Vector2(18f, 5f), new Vector2(18f, 5f) };
            for (int i = 0; i < 4; i++)
            {
                Image tick = UITheme.NewImage("tick " + i, hudCrosshair.transform, null, Color.white);
                crosshairTicks[i] = tick.rectTransform;
                UITheme.At(crosshairTicks[i], TextAnchor.MiddleCenter, positions[i].x, positions[i].y, sizes[i].x, sizes[i].y);
                UITheme.AddOutline(tick, new Color(0.1f, 0.04f, 0.3f, 0.75f), new Vector2(1.6f, -1.6f));
            }
            crosshairDot = UITheme.NewImage("dot", hudCrosshair.transform, UISprites.Circle(), UITheme.Sun);
            UITheme.At(crosshairDot.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, 9f, 9f);
            UITheme.AddOutline(crosshairDot, new Color(0.1f, 0.04f, 0.3f, 0.85f), new Vector2(1.6f, -1.6f));

            hitMarkerRoot = UITheme.NewImage("hit marker", hudCrosshair.transform, null, Color.clear).gameObject;
            UITheme.At(hitMarkerRoot.GetComponent<RectTransform>(), TextAnchor.MiddleCenter, 0f, 0f, 90f, 90f);
            for (int i = 0; i < 4; i++)
            {
                Image tick = UITheme.NewImage("mark " + i, hitMarkerRoot.transform, null, UITheme.Cherry);
                float sx = i < 2 ? 1f : -1f;
                float sy = i % 2 == 0 ? 1f : -1f;
                UITheme.At(tick.rectTransform, TextAnchor.MiddleCenter, sx * 15f, sy * 15f, 5f, 20f);
                tick.rectTransform.localRotation = Quaternion.Euler(0f, 0f, sx * sy * 45f);
                hitMarkerImages[i] = tick;
            }
            hitMarkerRoot.SetActive(false);
            hudCrosshair.SetActive(false);
        }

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
            hudTime.color = Color.Lerp(Color.white, MathX.Hex("#FFB3C0"), Mathf.Clamp01(urgency * 1.6f));
            hudTime.rectTransform.localScale = Vector3.one * (1f + urgency * (0.03f + Mathf.Sin(Time.unscaledTime * 8.5f) * 0.03f));
            if (hudTimerBar != null)
            {
                hudTimerBar.Set(total > 0f ? Mathf.Clamp01(time / total) : 0f);
                hudTimerBar.SetColor(Color.Lerp(UITheme.Yellow.Top, UITheme.Red.Top, urgency), Color.Lerp(UITheme.Yellow.Bottom, UITheme.Red.Bottom, urgency));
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
            if (hudObjectivePill != null) hudObjectivePill.SetActive(!string.IsNullOrEmpty(text));
        }

        public void SetBlend(float value, Color swatch)
        {
            if (hudBlendText == null) return;
            float v = Mathf.Clamp01(value);
            hudBlendText.text = Mathf.RoundToInt(v * 100f) + "%";
            hudBlendBar.Set(v);
            hudBlendBar.SetColor(Color.Lerp(UITheme.Red.Top, UITheme.Green.Top, v), Color.Lerp(UITheme.Red.Bottom, UITheme.Green.Bottom, v));
            hudBlendSwatch.color = swatch;
        }

        public void SetDetection(float value)
        {
            if (hudDetectionBar == null) return;
            hudDetectionBar.Set(Mathf.Clamp01(value));
            bool show = value > 0.02f;
            if (hudDetection.activeSelf != show) hudDetection.SetActive(show);
        }

        public void SetDanger(float value)
        {
            danger = Mathf.Clamp01(value);
            if (hudVignette != null) hudVignette.color = new Color(0.95f, 0.15f, 0.3f, danger * 0.6f);
        }

        public void SetPose(PoseName pose)
        {
            currentPose = pose;
            if (hudPoseCandy != null)
            {
                hudPoseCandy.Icon.sprite = UISprites.Icon(PoseIcon(pose));
                hudPoseCandy.SetLabel(Poses.Label(pose));
            }
            if (hudCrouchCandy != null)
            {
                PoseName shown = pose == PoseName.Stand ? PoseName.Crouch : pose == PoseName.Crouch ? PoseName.Stand : pose;
                hudCrouchCandy.Icon.sprite = UISprites.Icon(PoseIcon(shown));
                hudCrouchCandy.SetLabel(Poses.Label(shown));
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
            hudAmmoText.text = unlimited ? "UNLIMITED" : reloading ? "RELOADING" : ammo + " / " + max;
            hudAmmoText.fontSize = unlimited || reloading ? 38 : 62;
            for (int i = 0; i < ammoPips.Length; i++)
            {
                ammoPips[i].color = unlimited || i < ammo ? UITheme.Sun : new Color(1f, 1f, 1f, 0.2f);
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
            if (aimCandy != null)
            {
                aimCandy.Apply(aiming ? UITheme.Orange : UITheme.Purple);
                aimCandy.SetLabel(aiming ? "AIMING" : "AIM");
            }
        }

        public void HitMarker()
        {
            if (hitMarkerRoot == null) return;
            hitMarkerTime = 0.26f;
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
            float off = Mathf.Lerp(10f, 28f, crosshairSpread);
            crosshairTicks[0].anchoredPosition = new Vector2(0f, off);
            crosshairTicks[1].anchoredPosition = new Vector2(0f, -off);
            crosshairTicks[2].anchoredPosition = new Vector2(-off, 0f);
            crosshairTicks[3].anchoredPosition = new Vector2(off, 0f);
            float tickAlpha = Mathf.Lerp(1f, 0.7f, crosshairSpread);
            for (int i = 0; i < crosshairTicks.Length; i++)
            {
                Image image = crosshairTicks[i].GetComponent<Image>();
                if (image != null) image.color = new Color(1f, 1f, 1f, tickAlpha);
            }
            crosshairRing.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.72f, 1.06f, crosshairSpread);
            crosshairRing.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.8f, 0.4f, crosshairSpread));
            crosshairDot.color = new Color(UITheme.Sun.r, UITheme.Sun.g, UITheme.Sun.b, Mathf.Lerp(1f, 0.8f, crosshairSpread));

            if (hitMarkerTime > 0f)
            {
                hitMarkerTime -= dt;
                float t = Mathf.Clamp01(hitMarkerTime / 0.26f);
                float alpha = t * t;
                for (int i = 0; i < hitMarkerImages.Length; i++)
                {
                    Image image = hitMarkerImages[i];
                    if (image != null) image.color = new Color(UITheme.Cherry.r, UITheme.Cherry.g, UITheme.Cherry.b, alpha);
                }
                hitMarkerRoot.transform.localScale = Vector3.one * Mathf.Lerp(1.4f, 1f, 1f - t);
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
                hudJoystickRect.anchoredPosition = new Vector2(200f, 200f);
                hudJoystickRect.sizeDelta = new Vector2(230f, 230f);
                hudJoystickKnob.anchoredPosition = Vector2.zero;
            }
        }
    }
}
