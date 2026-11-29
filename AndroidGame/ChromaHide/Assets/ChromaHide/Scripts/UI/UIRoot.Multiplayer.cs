using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    /// <summary>Multiplayer menu, lobby, and room-code screens.</summary>
    public partial class UIRoot
    {
        private GameObject mpHomeScreen, mpCreatePanel, mpJoinPanel, mpLobbyScreen;
        private InputField mpJoinCodeInput, mpJoinNameInput, mpCreateNameInput;
        private Text mpLobbyCode, mpLobbyStatus, mpLobbyMap, mpHomeError, mpCreateError, mpJoinError;
        private Text mpReadyButtonText, mpStartButtonText, mpHunterButtonText;
        private Button mpHunterButton, mpHiderButton, mpReadyButton, mpStartButton;
        private RectTransform mpPlayerListContent;
        private readonly List<GameObject> mpPlayerRows = new List<GameObject>();
        private bool mpLocalReady;
        private int mpMenuLevel;
        private GameObject mpBlindOverlay, mpSpectateBanner;
        private Text mpBlindTimeText, mpSpectateText;

        private static void MpPlace(RectTransform rect, float x, float y, float w, float h)
        {
            UITheme.Place(rect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -y), new Vector2(w, h));
        }

        private GameObject MpScreen(string name)
        {
            GameObject screen = new GameObject(name, typeof(RectTransform));
            screen.transform.SetParent(content, false);
            RectTransform rect = screen.GetComponent<RectTransform>();
            UITheme.Stretch(rect);
            Image bg = screen.AddComponent<Image>();
            bg.color = new Color(UITheme.Ink.r, UITheme.Ink.g, UITheme.Ink.b, 0.96f);
            Image vignette = UITheme.NewImage("cinema vignette", screen.transform, UITheme.VignetteSprite, new Color(1f, 1f, 1f, 0.72f));
            UITheme.Stretch(vignette.rectTransform);
            Image cyanGlow = UITheme.NewImage("cyan glow", screen.transform, UITheme.SoftCircleSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.13f));
            UITheme.Place(cyanGlow.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(180f, -80f), new Vector2(720f, 720f));
            Image magentaGlow = UITheme.NewImage("magenta glow", screen.transform, UITheme.SoftCircleSprite, new Color(UITheme.Magenta.r, UITheme.Magenta.g, UITheme.Magenta.b, 0.1f));
            UITheme.Place(magentaGlow.rectTransform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0.5f), new Vector2(-160f, 80f), new Vector2(760f, 760f));
            cyanGlow.raycastTarget = false;
            magentaGlow.raycastTarget = false;
            vignette.raycastTarget = false;
            return screen;
        }

        private RectTransform MpPanel(GameObject screen, float w, float h)
        {
            Image panel = UITheme.NewPanel("panel", screen.transform, UITheme.Panel);
            RectTransform rect = panel.rectTransform;
            UITheme.Place(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            Image topRule = UITheme.NewImage("top accent", rect, UITheme.LineSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.55f));
            UITheme.Place(topRule.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -3f), new Vector2(-72f, 2f));
            Image magentaRule = UITheme.NewImage("magenta accent", rect, UITheme.LineSprite, new Color(UITheme.Magenta.r, UITheme.Magenta.g, UITheme.Magenta.b, 0.42f));
            UITheme.Place(magentaRule.rectTransform, new Vector2(0f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 1f), new Vector2(36f, -3f), new Vector2(-72f, 2f));
            topRule.raycastTarget = false;
            magentaRule.raycastTarget = false;
            return rect;
        }

        private Text MpText(Transform parent, string name, string text, int size, Color color, Font font, float x, float y, float w, float h, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            Text label = UITheme.NewText(name, parent, text, size, color, font, anchor);
            MpPlace(label.rectTransform, x, y, w, h);
            return label;
        }

        private Button MpButton(Transform parent, string name, string label, float x, float y, float w, float h, Color fill, int fontSize, UnityEngine.Events.UnityAction action)
        {
            Button button = UITheme.NewButton(name, parent, label, fontSize, new Vector2(w, h), fill, UITheme.Cream, Color.clear);
            MpPlace(button.GetComponent<RectTransform>(), x, y, w, h);
            button.onClick.AddListener(action);
            return button;
        }

        private InputField MpInput(Transform parent, string name, float x, float y, float w, float h, string placeholder)
        {
            Image bg = UITheme.NewPanel(name, parent, UITheme.PanelLight, false);
            MpPlace(bg.rectTransform, x, y, w, h);
            bg.raycastTarget = true;
            InputField input = bg.gameObject.AddComponent<InputField>();
            Text text = UITheme.NewText("text", bg.transform, "", 22, UITheme.Cream, UITheme.BodyBold, TextAnchor.MiddleLeft);
            UITheme.Stretch(text.rectTransform, 18f, 18f, 4f, 4f);
            Text ph = UITheme.NewText("placeholder", bg.transform, placeholder, 22, UITheme.Muted, UITheme.Body, TextAnchor.MiddleLeft);
            UITheme.Stretch(ph.rectTransform, 18f, 18f, 4f, 4f);
            input.textComponent = text;
            input.placeholder = ph;
            input.targetGraphic = bg;
            input.caretColor = UITheme.Primary;
            input.selectionColor = new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.35f);
            return input;
        }

        private void HideAllScreens()
        {
            if (menuScreen != null) menuScreen.SetActive(false);
            if (hudScreen != null) hudScreen.SetActive(false);
            if (paintScreen != null) paintScreen.SetActive(false);
            if (pauseScreen != null) pauseScreen.SetActive(false);
            if (resultsScreen != null) resultsScreen.SetActive(false);
            if (loadingScreen != null) loadingScreen.SetActive(false);
            if (howToScreen != null) howToScreen.SetActive(false);
            if (settingsScreen != null) settingsScreen.SetActive(false);
            if (poseWheelScreen != null) poseWheelScreen.SetActive(false);
        }

        private void ShowMultiplayerHome()
        {
            EnsureMultiplayerUI();
            EnsureSessionManager();
            HideMpScreens();
            HideAllScreens();
            mpHomeError.text = "";
            mpHomeScreen.SetActive(true);
        }

        private void ShowCreatePanel()
        {
            HideMpScreens();
            mpCreateError.text = "";
            if (string.IsNullOrEmpty(mpCreateNameInput.text)) mpCreateNameInput.text = "host";
            mpCreatePanel.SetActive(true);
        }

        private void ShowJoinPanel()
        {
            HideMpScreens();
            mpJoinError.text = "";
            if (string.IsNullOrEmpty(mpJoinNameInput.text)) mpJoinNameInput.text = "hider";
            mpJoinPanel.SetActive(true);
        }

        private void ShowLobby()
        {
            EnsureMultiplayerUI();
            EnsureSessionManager();
            MultiplayerSessionManager mgr = MultiplayerSessionManager.Instance;
            if (mgr == null || mgr.State == MultiplayerSessionManager.NetState.Offline)
            {
                ShowMultiplayerHome();
                return;
            }
            HideMpScreens();
            HideAllScreens();
            mpLobbyScreen.SetActive(true);
            RefreshLobby();
        }

        private void HideMpScreens()
        {
            if (mpHomeScreen != null) mpHomeScreen.SetActive(false);
            if (mpCreatePanel != null) mpCreatePanel.SetActive(false);
            if (mpJoinPanel != null) mpJoinPanel.SetActive(false);
            if (mpLobbyScreen != null) mpLobbyScreen.SetActive(false);
        }

        private void EnsureSessionManager()
        {
            if (MultiplayerSessionManager.Instance == null)
            {
                var go = new GameObject("MultiplayerSession");
                go.AddComponent<MultiplayerSessionManager>();
            }
            MultiplayerSessionManager mgr = MultiplayerSessionManager.Instance;
            if (mgr != null)
            {
                mgr.OnLobbyChanged -= RefreshLobby;
                mgr.OnLobbyChanged += RefreshLobby;
                mgr.OnSessionEnded -= HandleMpSessionEnded;
                mgr.OnSessionEnded += HandleMpSessionEnded;
                mgr.OnError -= HandleMpError;
                mgr.OnError += HandleMpError;
                mgr.OnNetworkStarted -= HandleMpNetworkStarted;
                mgr.OnNetworkStarted += HandleMpNetworkStarted;
            }
        }

        private void OnDestroy()
        {
            MultiplayerSessionManager mgr = MultiplayerSessionManager.Instance;
            if (mgr == null) return;
            mgr.OnLobbyChanged -= RefreshLobby;
            mgr.OnSessionEnded -= HandleMpSessionEnded;
            mgr.OnError -= HandleMpError;
            mgr.OnNetworkStarted -= HandleMpNetworkStarted;
        }

        private void HandleMpError(string message)
        {
            if (mpLobbyScreen != null && mpLobbyScreen.activeSelf && mpLobbyStatus != null) mpLobbyStatus.text = message;
            else if (mpHomeError != null) mpHomeError.text = message;
        }

        private void HandleMpSessionEnded()
        {
            mpLocalReady = false;
            if (mpLobbyScreen != null && mpLobbyScreen.activeSelf) ShowMultiplayerHome();
        }

        private void HandleMpNetworkStarted()
        {
            HideMpScreens();
        }

        private void EnsureMultiplayerUI()
        {
            if (mpHomeScreen != null) return;

            mpHomeScreen = MpScreen("MP Home");
            RectTransform home = MpPanel(mpHomeScreen, 780f, 650f);
            MpText(home, "title", "PLAY WITH FRIENDS", 52, UITheme.Cream, UITheme.Logo, 0f, 42f, 780f, 64f);
            MpText(home, "subtitle", "one hunts · the others hide", 22, UITheme.Muted, UITheme.Body, 0f, 108f, 780f, 32f);
            MpButton(home, "create", "CREATE A ROOM", 130f, 190f, 520f, 78f, UITheme.PrimaryDeep, 25, ShowCreatePanel);
            MpButton(home, "join", "JOIN WITH CODE", 130f, 286f, 520f, 78f, UITheme.ButtonGhost, 25, ShowJoinPanel);
            MpButton(home, "back", "BACK", 250f, 410f, 280f, 56f, UITheme.ButtonGhost, 18, () => { HideMpScreens(); SetState(GameState.Menu); });
            mpHomeError = MpText(home, "error", "", 17, UITheme.Crimson, UITheme.Body, 40f, 510f, 700f, 70f);
            mpHomeScreen.SetActive(false);

            mpCreatePanel = MpScreen("MP Create");
            RectTransform create = MpPanel(mpCreatePanel, 780f, 620f);
            MpText(create, "title", "CREATE ROOM", 48, UITheme.Cream, UITheme.Logo, 0f, 36f, 780f, 60f);
            MpText(create, "name label", "YOUR NAME", 15, UITheme.Muted, UITheme.BodyBold, 130f, 126f, 520f, 26f, TextAnchor.MiddleLeft);
            mpCreateNameInput = MpInput(create, "name", 130f, 156f, 520f, 56f, "host");
            Text createMap = MpText(create, "map", "", 20, UITheme.Muted, UITheme.Body, 40f, 238f, 700f, 32f);
            createMap.text = "map: " + LevelCatalog.Get(LevelCatalog.Sanitize(mpMenuLevel)).Name;
            MpButton(create, "create", "CREATE", 130f, 310f, 520f, 70f, UITheme.PrimaryDeep, 24, () =>
            {
                EnsureSessionManager();
                MultiplayerSessionManager.Instance.CreateRoom(mpMenuLevel, mpCreateNameInput.text);
            });
            MpButton(create, "back", "BACK", 250f, 404f, 280f, 54f, UITheme.ButtonGhost, 18, ShowMultiplayerHome);
            mpCreateError = MpText(create, "error", "", 17, UITheme.Crimson, UITheme.Body, 40f, 500f, 700f, 70f);
            mpCreatePanel.SetActive(false);

            mpJoinPanel = MpScreen("MP Join");
            RectTransform join = MpPanel(mpJoinPanel, 780f, 680f);
            MpText(join, "title", "JOIN ROOM", 48, UITheme.Cream, UITheme.Logo, 0f, 34f, 780f, 60f);
            MpText(join, "code label", "ROOM CODE", 15, UITheme.Muted, UITheme.BodyBold, 130f, 118f, 520f, 26f, TextAnchor.MiddleLeft);
            mpJoinCodeInput = MpInput(join, "code", 130f, 148f, 520f, 62f, "ABC123");
            mpJoinCodeInput.characterLimit = 6;
            MpText(join, "name label", "YOUR NAME", 15, UITheme.Muted, UITheme.BodyBold, 130f, 236f, 520f, 26f, TextAnchor.MiddleLeft);
            mpJoinNameInput = MpInput(join, "name", 130f, 266f, 520f, 56f, "hider");
            MpButton(join, "join", "JOIN", 130f, 368f, 520f, 70f, UITheme.PrimaryDeep, 24, () =>
            {
                string code = mpJoinCodeInput.text.Trim().ToUpperInvariant();
                if (code.Length < 4) { mpJoinError.text = "enter the room code"; return; }
                EnsureSessionManager();
                MultiplayerSessionManager.Instance.JoinRoom(code, mpJoinNameInput.text);
            });
            MpButton(join, "back", "BACK", 250f, 464f, 280f, 54f, UITheme.ButtonGhost, 18, ShowMultiplayerHome);
            mpJoinError = MpText(join, "error", "", 17, UITheme.Crimson, UITheme.Body, 40f, 560f, 700f, 70f);
            mpJoinPanel.SetActive(false);

            mpLobbyScreen = MpScreen("MP Lobby");
            RectTransform lobby = MpPanel(mpLobbyScreen, 840f, 960f);
            MpText(lobby, "title", "LOBBY", 42, UITheme.Cream, UITheme.Logo, 0f, 24f, 840f, 52f);
            Image codePill = UITheme.NewImage("code pill", lobby, UITheme.PanelSoftSprite, new Color(UITheme.PrimaryDeep.r, UITheme.PrimaryDeep.g, UITheme.PrimaryDeep.b, 0.62f));
            MpPlace(codePill.rectTransform, 250f, 74f, 340f, 50f);
            Image codeRing = UITheme.NewImage("code rim", codePill.transform, UITheme.PanelSoftSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.28f));
            UITheme.Stretch(codeRing.rectTransform, -1.5f, -1.5f, -1.5f, -1.5f);
            codeRing.type = Image.Type.Sliced;
            codeRing.fillCenter = false;
            mpLobbyCode = MpText(lobby, "code", "", 32, UITheme.PrimaryBright, UITheme.Display, 0f, 76f, 840f, 40f);
            mpLobbyMap = MpText(lobby, "map", "", 18, UITheme.Muted, UITheme.Body, 30f, 126f, 780f, 28f);
            RectTransform listRoot = UITheme.NewRect("players", lobby);
            MpPlace(listRoot, 60f, 158f, 720f, 372f);
            mpPlayerListContent = listRoot;

            MpText(lobby, "preference", "I WANT TO BE", 15, UITheme.Muted, UITheme.BodyBold, 0f, 546f, 840f, 26f);
            mpHiderButton = MpButton(lobby, "hider", "A HIDER", 140f, 578f, 260f, 58f, UITheme.ButtonGhost, 20, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.SetPreference(false);
            });
            mpHunterButton = MpButton(lobby, "hunter", "THE HUNTER", 440f, 578f, 260f, 58f, UITheme.ButtonGhost, 20, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.SetPreference(true);
            });
            mpHunterButtonText = mpHunterButton.GetComponentInChildren<Text>();
            mpReadyButton = MpButton(lobby, "ready", "READY", 140f, 654f, 260f, 62f, UITheme.Emerald, 22, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.SetReady(!mpLocalReady);
            });
            mpReadyButtonText = mpReadyButton.GetComponentInChildren<Text>();
            mpStartButton = MpButton(lobby, "start", "START", 440f, 654f, 260f, 62f, UITheme.PrimaryDeep, 22, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.StartMatch();
            });
            mpStartButtonText = mpStartButton.GetComponentInChildren<Text>();
            MpButton(lobby, "leave", "LEAVE ROOM", 280f, 736f, 280f, 52f, UITheme.ButtonGhost, 18, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.Leave();
            });
            mpLobbyStatus = MpText(lobby, "status", "", 17, UITheme.Muted, UITheme.Body, 40f, 810f, 760f, 92f);
            mpLobbyScreen.SetActive(false);
        }

        public void SetBlind(bool on, float seconds)
        {
            if (on) EnsureBlindOverlay();
            if (mpBlindOverlay != null) mpBlindOverlay.SetActive(on);
            if (on) SetBlindTime(seconds);
        }

        public void SetBlindTime(float seconds)
        {
            if (mpBlindTimeText != null) mpBlindTimeText.text = MathX.FormatTime(seconds);
        }

        private void EnsureBlindOverlay()
        {
            if (mpBlindOverlay != null) return;
            mpBlindOverlay = new GameObject("Hunter Blind", typeof(RectTransform));
            mpBlindOverlay.transform.SetParent(content, false);
            RectTransform rect = mpBlindOverlay.GetComponent<RectTransform>();
            UITheme.Stretch(rect);
            Image bg = mpBlindOverlay.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.94f);
            MpText(mpBlindOverlay.transform, "title", "WAIT BLIND", 48, UITheme.Cream, UITheme.Logo, 0f, 410f, 1920f, 62f);
            MpText(mpBlindOverlay.transform, "sub", "the hiders are painting themselves into the room", 20, UITheme.Muted, UITheme.Body, 0f, 480f, 1920f, 34f);
            mpBlindTimeText = MpText(mpBlindOverlay.transform, "time", "1:30", 74, UITheme.Primary, UITheme.Display, 0f, 540f, 1920f, 90f);
        }

        public void SetSpectating(bool on)
        {
            if (on && mpSpectateBanner == null)
            {
                mpSpectateBanner = new GameObject("Spectate Banner", typeof(RectTransform));
                mpSpectateBanner.transform.SetParent(content, false);
                RectTransform rect = mpSpectateBanner.GetComponent<RectTransform>();
                UITheme.Place(rect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(560f, 74f));
                Image bg = mpSpectateBanner.AddComponent<Image>();
                bg.sprite = UITheme.PanelSoftSprite;
                bg.type = Image.Type.Sliced;
                bg.color = new Color(UITheme.Crimson.r, UITheme.Crimson.g, UITheme.Crimson.b, 0.82f);
                mpSpectateText = UITheme.NewText("label", mpSpectateBanner.transform, "CAUGHT  ·  SPECTATING", 24, UITheme.Cream, UITheme.Display);
                UITheme.Stretch(mpSpectateText.rectTransform, 12f, 12f, 4f, 4f);
            }
            if (mpSpectateBanner != null) mpSpectateBanner.SetActive(on);
        }

        public void ShowMpScoreboard(RoundState round, bool hunterWin)
        {
            bool localIsHunter = MultiplayerGameMode.Instance != null && MultiplayerGameMode.Instance.IsHunter;
            bool localWin = localIsHunter ? hunterWin : !hunterWin;
            int found = round.HunterHits.Value;
            int escaped = round.AliveHiders.Value;
            int total = found + escaped;
            int shots = round.HunterShots.Value;
            int accuracy = shots > 0 ? Mathf.RoundToInt(100f * found / shots) : 0;
            string rating = hunterWin ? (accuracy >= 75 ? "S" : accuracy >= 50 ? "A" : "B") : (escaped == total ? "S" : escaped > 0 ? "A" : "C");
            ShowResults(localWin,
                hunterWin ? "HOUSE CLEANSED" : "UNSEEN",
                hunterWin ? "Every painted shape was found." : escaped + (escaped == 1 ? " hider escaped." : " hiders escaped."),
                rating,
                new[] { "HIDERS FOUND", "HIDERS LEFT", "SHOTS FIRED", "ACCURACY", "ROUND" },
                new[] { found + " / " + total, escaped.ToString(), shots.ToString(), accuracy + "%", "#" + round.RoundId.Value });
        }

        private void RefreshLobby()
        {
            MultiplayerSessionManager mgr = MultiplayerSessionManager.Instance;
            if (mgr == null || mpLobbyScreen == null) return;
            if (!mpLobbyScreen.activeSelf)
            {
                if (mgr.State == MultiplayerSessionManager.NetState.InLobby) ShowLobby();
                return;
            }
            mpLobbyCode.text = "CODE  " + mgr.JoinCode;
            string hostMap = LevelCatalog.Get(LevelCatalog.Sanitize(mgr.HostLevelId)).Name;
            string localMap = LevelCatalog.Get(LevelCatalog.Sanitize(mgr.LevelId)).Name;
            mpLobbyMap.text = mgr.HostMapMismatch
                ? "map: " + hostMap + "  ·  you have " + localMap + " — leave, switch map, rejoin"
                : "map: " + hostMap;
            mpLobbyMap.color = mgr.HostMapMismatch ? UITheme.Crimson : UITheme.Muted;
            mpLobbyStatus.text = mgr.StatusLine;
            UpdateMpPlayerList(mgr);

            bool wantsHunter = false;
            bool localIsHunter = false;
            bool hunterTakenByOther = false;
            mpLocalReady = false;
            bool hunterAssigned = false;
            bool everyoneReady = true;
            bool everyoneOnMap = true;
            for (int i = 0; i < mgr.players.Count; i++)
            {
                MultiplayerSessionManager.LobbyPlayer p = mgr.players[i];
                if (p.Id == mgr.PlayerId)
                {
                    wantsHunter = p.WantsHunter;
                    localIsHunter = p.IsHunter;
                    mpLocalReady = p.Ready;
                }
                else if (p.WantsHunter || p.IsHunter)
                {
                    hunterTakenByOther = true;
                }
                if (p.IsHunter) hunterAssigned = true;
                if (!p.Ready) everyoneReady = false;
                if (p.Level != mgr.HostLevelId) everyoneOnMap = false;
            }
            bool hunterSelectable = wantsHunter || localIsHunter || !hunterTakenByOther;
            mpHunterButton.interactable = hunterSelectable;
            Color hunterFill = wantsHunter ? UITheme.Crimson : UITheme.ButtonGhost;
            if (!hunterSelectable) hunterFill = Color.Lerp(hunterFill, UITheme.Muted, 0.55f);
            mpHiderButton.GetComponent<Image>().color = wantsHunter ? UITheme.ButtonGhost : UITheme.Emerald;
            mpHunterButton.GetComponent<Image>().color = hunterFill;
            if (mpHunterButtonText != null) mpHunterButtonText.text = hunterTakenByOther && !wantsHunter ? "HUNTER TAKEN" : "THE HUNTER";
            mpReadyButtonText.text = mpLocalReady ? "READY ✓" : "READY";
            mpStartButton.gameObject.SetActive(mgr.IsHost);
            mpStartButton.interactable = mgr.PlayerCount >= 2 && hunterAssigned && everyoneReady && everyoneOnMap && !mgr.HostMapMismatch;
            if (mgr.PlayerCount < 2) mpStartButtonText.text = "START (2+)";
            else if (!hunterAssigned) mpStartButtonText.text = "CHOOSE HUNTER";
            else if (!everyoneOnMap) mpStartButtonText.text = "MAP MISMATCH";
            else if (!everyoneReady) mpStartButtonText.text = "WAITING READY";
            else mpStartButtonText.text = "START";
        }

        private void UpdateMpPlayerList(MultiplayerSessionManager mgr)
        {
            while (mpPlayerRows.Count < mgr.players.Count)
            {
                int rowIndex = mpPlayerRows.Count;
                Button row = UITheme.NewButton("player " + rowIndex, mpPlayerListContent, "", 17, new Vector2(720f, 54f), UITheme.ButtonGhost, UITheme.Cream, Color.clear, false);
                MpPlace(row.GetComponent<RectTransform>(), 0f, rowIndex * 62f, 720f, 54f);
                Text rowLabel = row.GetComponentInChildren<Text>();
                rowLabel.alignment = TextAnchor.MiddleLeft;
                rowLabel.fontSize = 16;
                UITheme.Stretch(rowLabel.rectTransform, 54f, 18f, 3f, 3f);
                Image roleDot = UITheme.NewImage("role dot", row.transform, UITheme.CircleSprite, UITheme.Emerald);
                UITheme.Place(roleDot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 0f), new Vector2(18f, 18f));
                row.onClick.AddListener(() =>
                {
                    MultiplayerSessionManager m = MultiplayerSessionManager.Instance;
                    if (m != null && m.IsHost && rowIndex < m.players.Count) m.OverrideHunter(m.players[rowIndex].Id);
                });
                mpPlayerRows.Add(row.gameObject);
            }
            for (int i = 0; i < mpPlayerRows.Count; i++)
            {
                bool active = i < mgr.players.Count;
                mpPlayerRows[i].SetActive(active);
                if (!active) continue;
                MultiplayerSessionManager.LobbyPlayer p = mgr.players[i];
                Text label = mpPlayerRows[i].GetComponentInChildren<Text>();
                string role = p.IsHunter ? "HUNTER" : "hider";
                string host = p.IsHost ? " · host" : "";
                string ready = p.Ready ? " ✓" : "";
                string map = p.Level != mgr.HostLevelId ? " · wrong map" : "";
                string want = p.WantsHunter && !p.IsHunter ? " · wants hunter" : "";
                label.text = p.Name + host + " — " + role + ready + want + map;
                label.color = p.IsHunter ? UITheme.Crimson : (p.Level != mgr.HostLevelId ? UITheme.Crimson : UITheme.Cream);
                Image rowFill = mpPlayerRows[i].GetComponent<Image>();
                rowFill.color = p.IsHunter
                    ? new Color(UITheme.Crimson.r, UITheme.Crimson.g, UITheme.Crimson.b, 0.18f)
                    : p.Ready
                        ? new Color(UITheme.Emerald.r, UITheme.Emerald.g, UITheme.Emerald.b, 0.14f)
                        : UITheme.ButtonGhost;
                Transform dotTransform = mpPlayerRows[i].transform.Find("role dot");
                if (dotTransform != null)
                {
                    Image dot = dotTransform.GetComponent<Image>();
                    dot.color = p.IsHunter ? UITheme.Crimson : p.Ready ? UITheme.Emerald : UITheme.Muted;
                }
                mpPlayerRows[i].GetComponent<Button>().interactable = mgr.IsHost && !p.IsHunter;
            }
        }
    }
}
