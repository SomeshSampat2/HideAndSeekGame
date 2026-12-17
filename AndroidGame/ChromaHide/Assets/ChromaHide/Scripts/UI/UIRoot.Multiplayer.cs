using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    /// <summary>Multiplayer menu, lobby, and room-code screens.</summary>
    public partial class UIRoot
    {
        private class MpRow
        {
            public GameObject Root;
            public Button Button;
            public CandyButton Candy;
            public Image Avatar;
            public Text Initial;
            public Text Name;
            public Text Status;
        }

        private static readonly CandyStyle RowHunter = new CandyStyle("#FFE3E8", "#FFC2CE", "#E58EA1", "#00000000", "#2B1A6B");
        private static readonly CandyStyle RowReady = new CandyStyle("#E2FCEC", "#B6F2CF", "#7FD6A6", "#00000000", "#2B1A6B");

        private GameObject mpHomeScreen, mpCreatePanel, mpJoinPanel, mpLobbyScreen;
        private InputField mpJoinCodeInput, mpJoinNameInput, mpCreateNameInput;
        private Text mpLobbyStatus, mpLobbyMap, mpHomeError, mpCreateError, mpJoinError, mpCreateMap;
        private CandyButton mpLobbyCodePlate, mpHunterCandy, mpHiderCandy, mpReadyCandy, mpStartCandy;
        private Button mpHunterButton, mpHiderButton, mpReadyButton, mpStartButton;
        private Image mpCreateThumb;
        private RectTransform mpPlayerListContent;
        private readonly List<MpRow> mpPlayerRows = new List<MpRow>();
        private bool mpLocalReady;
        private int mpMenuLevel;
        private GameObject mpBlindOverlay, mpSpectateBanner;
        private Text mpBlindTimeText, mpSpectateText;

        private GameObject MpScreen(string name)
        {
            GameObject screen = new GameObject(name, typeof(RectTransform));
            screen.transform.SetParent(content, false);
            UITheme.Stretch(screen.GetComponent<RectTransform>());
            Image sky = UITheme.NewImage("sky", screen.transform, null, Color.white);
            UITheme.Stretch(sky.rectTransform);
            sky.raycastTarget = true;
            sky.gameObject.AddComponent<UIGradient>().Set(MathX.Hex("#5B2BE0"), MathX.Hex("#FF5FA8"));
            Image glow = UITheme.NewImage("glow", screen.transform, UISprites.SoftCircle(), new Color(1f, 0.85f, 0.4f, 0.32f));
            UITheme.At(glow.rectTransform, TextAnchor.MiddleCenter, 0f, 60f, 1500f, 1100f);
            UIBackdrop.Create((RectTransform)screen.transform, 14, UITheme.Confetti, 77u, 50f, 160f, 0.26f);
            return screen;
        }

        private InputField MpInput(Transform parent, string placeholder, float w, float h, int fontSize, bool upper)
        {
            RectTransform root = UITheme.NewRect("input", parent);
            root.sizeDelta = new Vector2(w, h);
            Image border = UITheme.NewRounded("border", root, h * 0.5f, UITheme.Plum);
            UITheme.Stretch(border.rectTransform);
            Image fill = UITheme.NewRoundedGradient("fill", root, h * 0.5f - 5f, Color.white, MathX.Hex("#EFE8FF"));
            UITheme.Stretch(fill.rectTransform, 5f, 5f, 5f, 5f);
            fill.raycastTarget = true;
            InputField input = root.gameObject.AddComponent<InputField>();
            Text text = UITheme.NewText("text", root, "", fontSize, UITheme.Ink, UITheme.BodyBlack, TextAnchor.MiddleLeft);
            UITheme.Stretch(text.rectTransform, 36f, 36f, 4f, 4f);
            text.supportRichText = false;
            Text ph = UITheme.NewText("placeholder", root, placeholder, fontSize, UITheme.WithAlpha(UITheme.InkSoft, 0.7f), UITheme.Body, TextAnchor.MiddleLeft);
            UITheme.Stretch(ph.rectTransform, 36f, 36f, 4f, 4f);
            input.textComponent = text;
            input.placeholder = ph;
            input.targetGraphic = fill;
            input.caretColor = UITheme.Grape;
            input.caretWidth = 4;
            input.customCaretColor = true;
            input.selectionColor = UITheme.WithAlpha(UITheme.Grape, 0.3f);
            if (upper) input.onValidateInput = (value, index, ch) => char.ToUpperInvariant(ch);
            return input;
        }

        private Button MpButton(Transform parent, string label, TextAnchor anchor, float x, float y, float w, float h, CandyStyle style, int fontSize, UIIcon? icon, UnityEngine.Events.UnityAction action)
        {
            Button button = UITheme.NewCandyButton("button " + label, parent, label, fontSize, new Vector2(w, h), style, icon, -1f, false, true);
            UITheme.At(button.GetComponent<RectTransform>(), anchor, x, y, w, h);
            button.onClick.AddListener(action);
            return button;
        }

        private Text MpError(Transform parent, float y)
        {
            Text error = UITheme.Caption("error", parent, "", 28, MathX.Hex("#D81B4A"), TextAnchor.UpperCenter);
            error.horizontalOverflow = HorizontalWrapMode.Wrap;
            UITheme.At(error.rectTransform, TextAnchor.UpperCenter, 0f, y, 760f, 80f);
            return error;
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
            mpCreateError.color = MathX.Hex("#D81B4A");
            mpCreateError.text = "";
            LevelDefinition level = LevelCatalog.Get(LevelCatalog.Sanitize(mpMenuLevel));
            mpCreateMap.text = level.Name;
            mpCreateThumb.sprite = UISprites.MapThumb(level.Id);
            if (string.IsNullOrEmpty(mpCreateNameInput.text)) mpCreateNameInput.text = "host";
            mpCreatePanel.SetActive(true);
        }

        private void ShowJoinPanel()
        {
            HideMpScreens();
            mpJoinError.color = MathX.Hex("#D81B4A");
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
            Color errorColor = MathX.Hex("#D81B4A");
            // Route the failure to whichever multiplayer panel is actually on screen; before
            // this, a failed create/join wrote to the hidden home panel and looked like a hang.
            if (mpCreatePanel != null && mpCreatePanel.activeSelf)
            {
                mpCreateError.color = errorColor;
                mpCreateError.text = message;
            }
            else if (mpJoinPanel != null && mpJoinPanel.activeSelf)
            {
                mpJoinError.color = errorColor;
                mpJoinError.text = message;
            }
            else if (mpLobbyScreen != null && mpLobbyScreen.activeSelf)
            {
                if (mpLobbyStatus != null) mpLobbyStatus.text = message;
            }
            else if (mpHomeError != null)
            {
                mpHomeError.text = message;
            }
        }

        private void HandleMpSessionEnded()
        {
            mpLocalReady = false;
            if (mpLobbyScreen != null && mpLobbyScreen.activeSelf) ShowMultiplayerHome();
        }

        private void HandleMpNetworkStarted()
        {
            // Relay is up but the host has not opened the doors yet: show the loading card
            // instead of leaving the frozen menu camera on screen during role assignment.
            HideMpScreens();
            SetLoading(0.86f, "Sealing the house…");
            SetState(GameState.Boot);
        }

        private void EnsureMultiplayerUI()
        {
            if (mpHomeScreen != null) return;

            mpHomeScreen = MpScreen("MP Home");
            RectTransform home = NewModal(mpHomeScreen, "home modal", new Vector2(860f, 720f), "WITH FRIENDS", UITheme.Pink, 0f);
            Text homeSub = UITheme.Copy("subtitle", home, "one hunts  ·  the others hide", 34, UITheme.InkSoft);
            UITheme.At(homeSub.rectTransform, TextAnchor.UpperCenter, 0f, 100f, 760f, 44f);
            MpButton(home, "CREATE A ROOM", TextAnchor.UpperCenter, 0f, 176f, 640f, 120f, UITheme.Green, 52, UIIcon.Star, ShowCreatePanel);
            MpButton(home, "JOIN WITH CODE", TextAnchor.UpperCenter, 0f, 322f, 640f, 120f, UITheme.Blue, 52, UIIcon.Friends, ShowJoinPanel);
            MpButton(home, "BACK", TextAnchor.UpperCenter, 0f, 482f, 340f, 94f, UITheme.Glass, 42, UIIcon.Back, () =>
            {
                HideMpScreens();
                SetState(GameState.Menu);
            });
            mpHomeError = MpError(home, 600f);
            mpHomeScreen.SetActive(false);

            mpCreatePanel = MpScreen("MP Create");
            RectTransform create = NewModal(mpCreatePanel, "create modal", new Vector2(860f, 780f), "CREATE ROOM", UITheme.Green, 0f);
            SectionLabel(create, "YOUR NAME", TextAnchor.UpperLeft, 110f, 100f, 400f);
            mpCreateNameInput = MpInput(create, "host", 640f, 92f, 38, false);
            UITheme.At((RectTransform)mpCreateNameInput.transform, TextAnchor.UpperCenter, 0f, 138f, 640f, 92f);
            RectTransform mapRow = UITheme.NewRect("map row", create);
            UITheme.At(mapRow, TextAnchor.UpperCenter, 0f, 252f, 640f, 120f);
            Image mapBack = UITheme.NewRoundedGradient("back", mapRow, 34f, MathX.Hex("#EFE8FF"), MathX.Hex("#E1D6FF"));
            UITheme.Stretch(mapBack.rectTransform);
            mpCreateThumb = UITheme.NewImage("thumb", mapRow, UISprites.MapThumb(LevelCatalog.Sanitize(mpMenuLevel)), Color.white);
            mpCreateThumb.type = Image.Type.Simple;
            UITheme.At(mpCreateThumb.rectTransform, TextAnchor.MiddleLeft, 14f, 0f, 156f, 100f);
            Text mapTag = UITheme.Caption("tag", mapRow, "MAP", 24, UITheme.InkSoft, TextAnchor.MiddleLeft);
            UITheme.At(mapTag.rectTransform, TextAnchor.UpperLeft, 190f, 22f, 300f, 28f);
            mpCreateMap = UITheme.Heading("map", mapRow, LevelCatalog.Get(LevelCatalog.Sanitize(mpMenuLevel)).Name, 36, UITheme.Ink, Color.clear, TextAnchor.MiddleLeft, 0f, false);
            UITheme.At(mpCreateMap.rectTransform, TextAnchor.UpperLeft, 190f, 50f, 440f, 52f);
            MpButton(create, "CREATE", TextAnchor.UpperCenter, 0f, 400f, 640f, 118f, UITheme.Yellow, 56, UIIcon.Play, () =>
            {
                if (MultiplayerSessionManager.Instance != null &&
                    (MultiplayerSessionManager.Instance.State == MultiplayerSessionManager.NetState.SigningIn || MultiplayerSessionManager.Instance.State == MultiplayerSessionManager.NetState.Starting)) return;
                EnsureSessionManager();
                mpCreateError.color = UITheme.InkSoft;
                mpCreateError.text = "Creating room…";
                MultiplayerSessionManager.Instance.CreateRoom(mpMenuLevel, mpCreateNameInput.text);
            });
            MpButton(create, "BACK", TextAnchor.UpperCenter, 0f, 544f, 340f, 94f, UITheme.Glass, 42, UIIcon.Back, ShowMultiplayerHome);
            mpCreateError = MpError(create, 664f);
            mpCreatePanel.SetActive(false);

            mpJoinPanel = MpScreen("MP Join");
            RectTransform join = NewModal(mpJoinPanel, "join modal", new Vector2(860f, 800f), "JOIN ROOM", UITheme.Blue, 0f);
            SectionLabel(join, "ROOM CODE", TextAnchor.UpperLeft, 110f, 100f, 400f);
            mpJoinCodeInput = MpInput(join, "ABC123", 640f, 112f, 56, true);
            mpJoinCodeInput.characterLimit = 6;
            UITheme.At((RectTransform)mpJoinCodeInput.transform, TextAnchor.UpperCenter, 0f, 138f, 640f, 112f);
            SectionLabel(join, "YOUR NAME", TextAnchor.UpperLeft, 110f, 276f, 400f);
            mpJoinNameInput = MpInput(join, "hider", 640f, 92f, 38, false);
            UITheme.At((RectTransform)mpJoinNameInput.transform, TextAnchor.UpperCenter, 0f, 314f, 640f, 92f);
            MpButton(join, "JOIN", TextAnchor.UpperCenter, 0f, 440f, 640f, 118f, UITheme.Yellow, 56, UIIcon.Play, () =>
            {
                string code = mpJoinCodeInput.text.Trim().ToUpperInvariant();
                if (code.Length < 4)
                {
                    mpJoinError.color = MathX.Hex("#D81B4A");
                    mpJoinError.text = "Enter the room code";
                    return;
                }
                if (MultiplayerSessionManager.Instance != null &&
                    (MultiplayerSessionManager.Instance.State == MultiplayerSessionManager.NetState.SigningIn || MultiplayerSessionManager.Instance.State == MultiplayerSessionManager.NetState.Starting)) return;
                EnsureSessionManager();
                mpJoinError.color = UITheme.InkSoft;
                mpJoinError.text = "Joining room…";
                MultiplayerSessionManager.Instance.JoinRoom(code, mpJoinNameInput.text);
            });
            MpButton(join, "BACK", TextAnchor.UpperCenter, 0f, 584f, 340f, 94f, UITheme.Glass, 42, UIIcon.Back, ShowMultiplayerHome);
            mpJoinError = MpError(join, 704f);
            mpJoinPanel.SetActive(false);

            mpLobbyScreen = MpScreen("MP Lobby");
            RectTransform lobby = NewModal(mpLobbyScreen, "lobby modal", new Vector2(1500f, 780f), "LOBBY", UITheme.Purple, 0f);
            RectTransform codePlate = UITheme.NewPlate("code", lobby, "CODE  ------", 58, new Vector2(600f, 100f), UITheme.Yellow, UIIcon.Star);
            UITheme.At(codePlate, TextAnchor.UpperCenter, 0f, 92f, 600f, 100f);
            mpLobbyCodePlate = codePlate.GetComponent<CandyButton>();
            mpLobbyMap = UITheme.Caption("map", lobby, "", 28, UITheme.InkSoft, TextAnchor.MiddleCenter);
            UITheme.At(mpLobbyMap.rectTransform, TextAnchor.UpperCenter, 0f, 206f, 1380f, 36f);

            RectTransform listRoot = UITheme.NewRect("players", lobby);
            UITheme.At(listRoot, TextAnchor.UpperLeft, 56f, 256f, 760f, 424f);
            mpPlayerListContent = listRoot;

            SectionLabel(lobby, "I WANT TO BE", TextAnchor.UpperLeft, 860f, 256f, 400f);
            mpHiderButton = MpButton(lobby, "A HIDER", TextAnchor.UpperLeft, 860f, 294f, 292f, 98f, UITheme.Glass, 38, UIIcon.Drop, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.SetPreference(false);
            });
            mpHiderCandy = mpHiderButton.GetComponent<CandyButton>();
            mpHunterButton = MpButton(lobby, "THE HUNTER", TextAnchor.UpperLeft, 1164f, 294f, 292f, 98f, UITheme.Glass, 34, UIIcon.Crosshair, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.SetPreference(true);
            });
            mpHunterCandy = mpHunterButton.GetComponent<CandyButton>();
            mpReadyButton = MpButton(lobby, "READY", TextAnchor.UpperLeft, 860f, 414f, 596f, 108f, UITheme.Green, 52, UIIcon.Check, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.SetReady(!mpLocalReady);
            });
            mpReadyCandy = mpReadyButton.GetComponent<CandyButton>();
            mpStartButton = MpButton(lobby, "START", TextAnchor.UpperLeft, 860f, 540f, 596f, 108f, UITheme.Blue, 52, UIIcon.Play, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.StartMatch();
            });
            mpStartCandy = mpStartButton.GetComponent<CandyButton>();
            MpButton(lobby, "LEAVE", TextAnchor.UpperLeft, 860f, 670f, 296f, 76f, UITheme.Red, 34, UIIcon.Back, () =>
            {
                if (MultiplayerSessionManager.Instance != null) MultiplayerSessionManager.Instance.Leave();
            });
            mpLobbyStatus = UITheme.Caption("status", lobby, "", 27, UITheme.InkSoft, TextAnchor.UpperLeft);
            mpLobbyStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
            UITheme.At(mpLobbyStatus.rectTransform, TextAnchor.UpperLeft, 1180f, 662f, 280f, 90f);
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
            // A light overlay over the sealed waiting room: it must never block touch look or movement.
            mpBlindOverlay = new GameObject("Hunter Wait", typeof(RectTransform));
            mpBlindOverlay.transform.SetParent(content, false);
            UITheme.Stretch(mpBlindOverlay.GetComponent<RectTransform>());
            Image dim = UITheme.NewImage("dim", mpBlindOverlay.transform, null, UITheme.Scrim(0.14f));
            UITheme.Stretch(dim.rectTransform);
            dim.raycastTarget = false;
            Text sub = UITheme.Heading("sub", mpBlindOverlay.transform, "the hiders are hiding  ·  the doors open when the clock ends", 34, Color.white, MathX.Hex("#3A1290"), TextAnchor.MiddleCenter, 4f, false);
            UITheme.At(sub.rectTransform, TextAnchor.UpperCenter, 0f, 312f, 1500f, 50f);
            sub.raycastTarget = false;
            mpBlindTimeText = UITheme.Heading("time", mpBlindOverlay.transform, "1:30", 120, UITheme.Sun, MathX.Hex("#7A3A00"), TextAnchor.MiddleCenter, 10f, true);
            UITheme.At(mpBlindTimeText.rectTransform, TextAnchor.UpperCenter, 0f, 358f, 700f, 150f);
            mpBlindTimeText.raycastTarget = false;
        }

        public void SetSpectating(bool on)
        {
            if (on && mpSpectateBanner == null)
            {
                RectTransform banner = UITheme.NewPlate("Spectate Banner", content, "CAUGHT  ·  SPECTATING", 54, new Vector2(820f, 104f), UITheme.Red, UIIcon.Eye);
                UITheme.At(banner, TextAnchor.UpperCenter, 0f, 190f, 820f, 104f);
                mpSpectateBanner = banner.gameObject;
                mpSpectateText = banner.GetComponent<CandyButton>().Label;
                PopIn(banner, 0f, new Vector2(0f, 60f), 0.5f, 0.7f);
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
            mpLobbyCodePlate.SetLabel("CODE  " + mgr.JoinCode);
            string hostMap = LevelCatalog.Get(LevelCatalog.Sanitize(mgr.HostLevelId)).Name;
            string localMap = LevelCatalog.Get(LevelCatalog.Sanitize(mgr.LevelId)).Name;
            mpLobbyMap.text = mgr.HostMapMismatch
                ? "Map: " + hostMap + "  ·  you have " + localMap + " - leave, switch map, rejoin"
                : "Map: " + hostMap;
            mpLobbyMap.color = mgr.HostMapMismatch ? MathX.Hex("#D81B4A") : UITheme.InkSoft;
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
            UITheme.SetEnabled(mpHunterButton, hunterSelectable);
            mpHiderCandy.Apply(wantsHunter ? UITheme.Glass : UITheme.Green);
            mpHunterCandy.Apply(wantsHunter ? UITheme.Red : UITheme.Glass);
            mpHunterCandy.SetLabel(hunterTakenByOther && !wantsHunter ? "HUNTER TAKEN" : "THE HUNTER");
            mpReadyCandy.Apply(mpLocalReady ? UITheme.Green : UITheme.Yellow);
            mpReadyCandy.SetLabel(mpLocalReady ? "READY!" : "READY?");
            mpStartButton.gameObject.SetActive(mgr.IsHost);
            bool canStart = mgr.PlayerCount >= 2 && hunterAssigned && everyoneReady && everyoneOnMap && !mgr.HostMapMismatch;
            UITheme.SetEnabled(mpStartButton, canStart);
            string startText;
            if (mgr.PlayerCount < 2) startText = "START (2+)";
            else if (!hunterAssigned) startText = "CHOOSE HUNTER";
            else if (!everyoneOnMap) startText = "MAP MISMATCH";
            else if (!everyoneReady) startText = "WAITING READY";
            else startText = "START";
            mpStartCandy.SetLabel(startText);
        }

        private MpRow NewMpRow(int rowIndex)
        {
            Vector2 size = new Vector2(760f, 76f);
            Button button = UITheme.NewCandyButton("player " + rowIndex, mpPlayerListContent, null, 0, size, UITheme.Glass, null, 8f);
            UITheme.At(button.GetComponent<RectTransform>(), TextAnchor.UpperLeft, 0f, rowIndex * 84f, size.x, size.y);
            CandyButton candy = button.GetComponent<CandyButton>();
            MpRow row = new MpRow { Root = button.gameObject, Button = button, Candy = candy };
            row.Avatar = UITheme.NewImage("avatar", candy.Face, UISprites.Circle(), UITheme.Grape);
            UITheme.At(row.Avatar.rectTransform, TextAnchor.MiddleLeft, 14f, 0f, 54f, 54f);
            UITheme.AddStroke(row.Avatar, UITheme.Purple.Deep, 3f, Color.clear, Vector2.zero, 10);
            row.Initial = UITheme.Heading("initial", row.Avatar.transform, "?", 30, Color.white, Color.clear, TextAnchor.MiddleCenter, 0f, false);
            UITheme.Stretch(row.Initial.rectTransform);
            row.Name = UITheme.Heading("name", candy.Face, "", 34, UITheme.Ink, Color.clear, TextAnchor.MiddleLeft, 0f, false);
            UITheme.At(row.Name.rectTransform, TextAnchor.MiddleLeft, 84f, 0f, 330f, 50f);
            row.Status = UITheme.Caption("status", candy.Face, "", 24, UITheme.InkSoft, TextAnchor.MiddleRight);
            UITheme.At(row.Status.rectTransform, TextAnchor.MiddleRight, 22f, 0f, 330f, 36f);
            button.onClick.AddListener(() =>
            {
                MultiplayerSessionManager m = MultiplayerSessionManager.Instance;
                if (m != null && m.IsHost && rowIndex < m.players.Count) m.OverrideHunter(m.players[rowIndex].Id);
            });
            return row;
        }

        private void UpdateMpPlayerList(MultiplayerSessionManager mgr)
        {
            while (mpPlayerRows.Count < mgr.players.Count) mpPlayerRows.Add(NewMpRow(mpPlayerRows.Count));
            for (int i = 0; i < mpPlayerRows.Count; i++)
            {
                bool active = i < mgr.players.Count;
                mpPlayerRows[i].Root.SetActive(active);
                if (!active) continue;
                MultiplayerSessionManager.LobbyPlayer p = mgr.players[i];
                MpRow row = mpPlayerRows[i];
                bool wrongMap = p.Level != mgr.HostLevelId;
                row.Name.text = p.Name + (p.IsHost ? "  (host)" : "");
                row.Initial.text = string.IsNullOrEmpty(p.Name) ? "?" : p.Name.Substring(0, 1).ToUpperInvariant();
                string status = p.IsHunter ? "HUNTER" : "HIDER";
                if (p.Ready) status += "  ·  READY";
                if (p.WantsHunter && !p.IsHunter) status += "  ·  WANTS HUNTER";
                if (wrongMap) status += "  ·  WRONG MAP";
                row.Status.text = status;
                row.Status.color = p.IsHunter || wrongMap ? MathX.Hex("#D81B4A") : p.Ready ? MathX.Hex("#14A552") : UITheme.InkSoft;
                row.Candy.Apply(p.IsHunter ? RowHunter : p.Ready ? RowReady : UITheme.Glass);
                row.Avatar.color = p.IsHunter ? UITheme.Cherry : p.Ready ? UITheme.Mint : UITheme.Grape;
                row.Button.interactable = mgr.IsHost && !p.IsHunter;
            }
        }
    }
}
