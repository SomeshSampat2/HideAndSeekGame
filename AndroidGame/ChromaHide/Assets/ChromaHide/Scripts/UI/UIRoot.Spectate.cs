using System;
using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    /// <summary>Hider-side WATCH controls: the entry button and the bar that steps between players' views.</summary>
    public partial class UIRoot
    {
        public Action OnWatch;
        public Action OnWatchExit;
        public Action<int> OnWatchCycle;

        private GameObject hudWatchButton;
        private RectTransform watchBar;
        private RectTransform watchInfo;
        private Text watchTag;
        private Text watchName;
        private Button watchPrevButton;
        private Button watchNextButton;
        private Button watchExitButton;
        private bool watchAvailable;
        private bool watching;
        private bool watchCanExit;
        private bool watchWarn;
        private SpectateKind watchKind;
        private SpectateSubject watchShown;
        private int watchShownIndex = -1;
        private int watchShownCount = -1;
        private string watchShownStatus = "";

        private const float WatchBarHeight = 124f;
        private const float WatchRound = 92f;
        private const float WatchExitWidth = 300f;

        public bool Watching
        {
            get { return watching; }
        }

        private void BuildSpectateHud()
        {
            Button watch = UITheme.NewRoundButton("watch", hudScreen.transform, UIIcon.Eye, 104f, UITheme.Teal, "WATCH");
            UITheme.At(watch.GetComponent<RectTransform>(), TextAnchor.UpperRight, 34f, 168f, 104f, 104f);
            watch.onClick.AddListener(() => OnWatch?.Invoke());
            hudWatchButton = watch.gameObject;
            hudWatchButton.SetActive(false);

            watchBar = UITheme.NewGlass("watch bar", hudScreen.transform, new Vector2(1240f, WatchBarHeight), 62f, 0.9f);
            UITheme.At(watchBar, TextAnchor.LowerCenter, 0f, 30f, 1240f, WatchBarHeight);

            watchPrevButton = UITheme.NewRoundButton("watch prev", watchBar, UIIcon.Back, WatchRound, UITheme.Purple);
            watchPrevButton.onClick.AddListener(() => OnWatchCycle?.Invoke(-1));
            watchNextButton = UITheme.NewRoundButton("watch next", watchBar, UIIcon.Back, WatchRound, UITheme.Purple);
            watchNextButton.GetComponent<CandyButton>().Icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
            watchNextButton.onClick.AddListener(() => OnWatchCycle?.Invoke(1));
            watchExitButton = UITheme.NewCandyButton("watch exit", watchBar, "BACK TO ME", 34, new Vector2(WatchExitWidth, WatchRound), UITheme.Orange, UIIcon.Stand);
            watchExitButton.onClick.AddListener(() => OnWatchExit?.Invoke());

            watchInfo = UITheme.NewRect("info", watchBar);
            watchTag = UITheme.Caption("tag", watchInfo, "", 25, UITheme.Mint, TextAnchor.MiddleCenter);
            UITheme.Place(watchTag.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(0f, 32f));
            UITheme.AddStroke(watchTag, HudStroke, 3f, Color.clear, Vector2.zero, 8);
            watchName = UITheme.Heading("name", watchInfo, "", 48, Color.white, HudStroke, TextAnchor.MiddleCenter, 4f, true);
            UITheme.Place(watchName.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(0f, 66f));

            PopIn(watchBar, 0f, new Vector2(0f, -60f), 0.35f, 0.9f);
            watchBar.gameObject.SetActive(false);
        }

        private void RelayoutWatchBar()
        {
            bool arrows = watchShownCount > 1;
            watchBar.sizeDelta = new Vector2(watchCanExit ? 1240f : 940f, WatchBarHeight);
            watchPrevButton.gameObject.SetActive(arrows);
            watchNextButton.gameObject.SetActive(arrows);
            watchExitButton.gameObject.SetActive(watchCanExit);

            UITheme.At(watchPrevButton.GetComponent<RectTransform>(), TextAnchor.MiddleLeft, 22f, 6f, WatchRound, WatchRound);
            float rightEdge = 22f;
            if (watchCanExit)
            {
                UITheme.At(watchExitButton.GetComponent<RectTransform>(), TextAnchor.MiddleRight, rightEdge, 6f, WatchExitWidth, WatchRound);
                rightEdge += WatchExitWidth + 18f;
            }
            UITheme.At(watchNextButton.GetComponent<RectTransform>(), TextAnchor.MiddleRight, rightEdge, 6f, WatchRound, WatchRound);

            float left = arrows ? 22f + WatchRound + 14f : 36f;
            float right = arrows ? rightEdge + WatchRound + 14f : (watchCanExit ? rightEdge : 36f);
            UITheme.Stretch(watchInfo, left, right, 0f, 0f);
        }

        /// <summary>The WATCH button is offered to a hider during the hunt, until they are caught.</summary>
        public void SetWatchAvailable(bool available)
        {
            watchAvailable = available;
            UpdateRoleControls();
        }

        public void SetWatching(bool on, bool canExit)
        {
            watching = on;
            watchCanExit = canExit;
            if (!on)
            {
                watchWarn = false;
                watchShown = null;
                watchShownIndex = -1;
                watchShownCount = -1;
                watchShownStatus = "";
            }
            UpdateRoleControls();
            if (on && watchBar != null) RelayoutWatchBar();
        }

        public void SetWatchTarget(SpectateSubject subject, int index, int count)
        {
            if (!watching || watchTag == null || subject == null) return;
            crosshairTarget = subject.Aiming ? 0f : 1f;
            string status = subject.Status;
            if (subject == watchShown && index == watchShownIndex && count == watchShownCount && status == watchShownStatus) return;

            bool kindChanged = subject.Kind != watchKind || watchShown == null;
            bool countChanged = count != watchShownCount;
            watchShown = subject;
            watchKind = subject.Kind;
            watchShownIndex = index;
            watchShownCount = count;
            watchShownStatus = status;
            ApplyWatchLabels();
            if (kindChanged) UpdateRoleControls();
            if (countChanged) RelayoutWatchBar();
        }

        public void SetWatchWarning(bool on)
        {
            if (watchWarn == on) return;
            watchWarn = on;
            if (watching && watchShown != null) ApplyWatchLabels();
        }

        private void ApplyWatchLabels()
        {
            if (watchShown == null) return;
            string name = watchShown.Name;
            if (name.Length > 14) name = name.Substring(0, 14);
            watchName.text = name;

            bool hunter = watchShown.Kind == SpectateKind.Hunter;
            if (watchWarn)
            {
                watchTag.text = "HUNTER IS CLOSE TO YOU  ·  BACK TO ME!";
                return;
            }
            string tag = hunter ? "HUNTER" : "HIDER";
            if (watchShownCount > 1) tag += "  ·  " + (watchShownIndex + 1) + " / " + watchShownCount;
            if (watchShownStatus.Length > 0) tag += "  ·  " + watchShownStatus;
            watchTag.text = tag;
            watchTag.color = hunter ? UITheme.Cherry : UITheme.Mint;
        }

        private void UpdateWatchLive()
        {
            if (!watching || watchTag == null || !watchWarn) return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9f);
            watchTag.color = Color.Lerp(UITheme.Cherry, Color.white, pulse);
        }

        private void RefreshWatchUi()
        {
            if (hudWatchButton == null) return;
            bool hider = Role == PlayerRole.Hider;
            hudWatchButton.SetActive(watchAvailable && !watching && hider && State == GameState.Hunt);
            watchBar.gameObject.SetActive(watching);
            if (hudObjectivePill != null && hudObjective != null)
                hudObjectivePill.SetActive(!watching && !string.IsNullOrEmpty(hudObjective.text));
        }
    }
}
