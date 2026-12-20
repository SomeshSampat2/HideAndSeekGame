using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChromaHide
{
    public partial class UIRoot : MonoBehaviour
    {
        public Action OnPlay;
        public Action OnPause;
        public Action OnResume;
        public Action OnRestart;
        public Action OnQuit;
        public Action OnRetry;
        public Action OnMenu;
        public Action<PlayerRole> OnRole;
        public Action<LevelId> OnMap;
        public Action<QualityLevel> OnQuality;
        public Action<float> OnVolume;
        public Action<float> OnSensitivity;
        public Action<bool> OnInvert;
        public Action<bool> OnAtmosphere;
        public Action OnPaintDone;
        public Action OnPaintReset;
        public Action OnPaintOpen;
        public Action OnPaintTurn;
        public Action OnPoseOpen;
        public Action OnCrouch;
        public Action OnRelease;
        public Action OnFire;
        public Action OnReload;
        public Action<bool> OnAim;
        public Action<PoseName> OnPose;
        public Action<Color> OnPaintColor;
        public Action<float> OnPaintValue;
        public Action<float> OnBrushSize;
        public Action<float> OnPaintOpacity;
        public Action<float> OnRoughness;
        public Action<float> OnMetalness;
        public Action<bool> OnEyedropperToggle;
        public Action OnPrivacyOptions;

        public TouchInput Touch;
        public GameState State = GameState.Boot;
        public PlayerRole Role = PlayerRole.Hider;
        public LevelId Level = LevelId.Mansion;

        private Canvas canvas;
        private RectTransform content;
        private GameObject menuScreen;
        private GameObject hudScreen;
        private GameObject paintScreen;
        private GameObject pauseScreen;
        private GameObject resultsScreen;
        private GameObject howToScreen;
        private GameObject settingsScreen;
        private GameObject loadingScreen;
        private GameObject poseWheelScreen;
        private GameObject toastObject;
        private Text toastText;
        private Coroutine toastRoutine;

        private bool built;

        public void Build()
        {
            if (built) return;
            built = true;
            UITheme.Init();

            if (EventSystem.current == null)
            {
                GameObject events = new GameObject("EventSystem");
                events.AddComponent<EventSystem>();
                events.AddComponent<StandaloneInputModule>();
            }

            GameObject canvasGo = new GameObject("UI Canvas");
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject contentGo = new GameObject("Safe Area", typeof(RectTransform));
            contentGo.transform.SetParent(canvasGo.transform, false);
            content = contentGo.GetComponent<RectTransform>();
            UITheme.Stretch(content);
            contentGo.AddComponent<SafeAreaFitter>();

            BuildLoading();
            BuildMenu();
            BuildHud();
            BuildPaint();
            BuildPoseWheel();
            BuildPause();
            BuildSettings();
            BuildHowTo();
            BuildResults();
            BuildToast();

            RectTransform fx = UITheme.NewRect("fx layer", canvasGo.transform);
            UITheme.Stretch(fx);
            UIFx.Create(fx);

            SetState(GameState.Boot);
        }

        public void SetState(GameState state)
        {
            State = state;
            if (state != GameState.Hunt && state != GameState.Paused)
            {
                watching = false;
                watchWarn = false;
                watchAvailable = false;
            }
            if (menuScreen != null) menuScreen.SetActive(state == GameState.Menu);
            if (hudScreen != null) hudScreen.SetActive(state == GameState.Prep || state == GameState.Hunt || state == GameState.Paused || state == GameState.Caught);
            if (paintScreen != null) paintScreen.SetActive(false);
            if (pauseScreen != null) pauseScreen.SetActive(state == GameState.Paused);
            if (resultsScreen != null) resultsScreen.SetActive(state == GameState.Results);
            if (loadingScreen != null) loadingScreen.SetActive(state == GameState.Boot);
            if (howToScreen != null) howToScreen.SetActive(false);
            if (settingsScreen != null) settingsScreen.SetActive(false);
            if (poseWheelScreen != null) poseWheelScreen.SetActive(false);
            UpdateRoleControls();
        }

        public void SetHudVisible(bool visible)
        {
            if (hudScreen != null) hudScreen.SetActive(visible);
        }

        public void SetRole(PlayerRole role)
        {
            Role = role;
            UpdateRoleButtons();
            UpdateRoleControls();
        }

        public void SetLevel(LevelId level)
        {
            Level = LevelCatalog.Sanitize((int)level);
            SetMapName(LevelCatalog.Get(Level).Name);
            UpdateMapButtons();
            UpdateRoleButtons();
        }

        public void ShowHowTo()
        {
            if (howToScreen != null) howToScreen.SetActive(true);
        }

        public void ShowSettings()
        {
            if (settingsScreen != null) settingsScreen.SetActive(true);
        }

        public void HideModals()
        {
            if (howToScreen != null) howToScreen.SetActive(false);
            if (settingsScreen != null) settingsScreen.SetActive(false);
        }

        private GameObject MakeScreen(string name)
        {
            RectTransform rect = UITheme.NewRect(name, content);
            UITheme.Stretch(rect);
            return rect.gameObject;
        }

        private void Update()
        {
            if (!built) return;
            UpdatePaintLive();
            UpdateHudLive();
            if (privacyButton != null)
            {
                bool show = AdManager.Instance != null && AdManager.Instance.PrivacyOptionsRequired;
                if (privacyButton.gameObject.activeSelf != show) privacyButton.gameObject.SetActive(show);
            }
        }

        // ---------------------------------------------------------------- shared building blocks

        private Image Dimmer(Transform parent, float alpha)
        {
            Image dim = UITheme.NewImage("dimmer", parent, null, UITheme.Scrim(alpha));
            UITheme.Stretch(dim.rectTransform);
            dim.raycastTarget = true;
            return dim;
        }

        /// <summary>A centred lavender card with a candy ribbon title. Children belong on the returned card.</summary>
        private RectTransform NewModal(GameObject screen, string name, Vector2 size, string title, CandyStyle ribbon, float dim = 0.72f)
        {
            Dimmer(screen.transform, dim);
            RectTransform pop = UITheme.NewRect(name, screen.transform);
            UITheme.At(pop, TextAnchor.MiddleCenter, 0f, 0f, size.x, size.y);
            RectTransform card = UITheme.NewCard("card", pop, size);
            UITheme.Stretch(card);
            RectTransform plate = UITheme.NewPlate("ribbon", card, title, 60, new Vector2(Mathf.Min(size.x - 140f, 640f), 102f), ribbon);
            UITheme.At(plate, TextAnchor.UpperCenter, 0f, -52f, plate.sizeDelta.x, plate.sizeDelta.y);
            UIPop popIn = pop.gameObject.AddComponent<UIPop>();
            popIn.Duration = 0.5f;
            popIn.FromScale = 0.82f;
            popIn.SlideFrom = new Vector2(0f, -40f);
            return card;
        }

        private Text SectionLabel(Transform parent, string text, TextAnchor anchor, float x, float y, float w)
        {
            Text label = UITheme.Caption("section", parent, text, 26, UITheme.InkSoft, TextAnchor.MiddleLeft);
            UITheme.At(label.rectTransform, anchor, x, y, w, 34f);
            return label;
        }

        private RectTransform Wrap(string name, Transform parent, TextAnchor anchor, float x, float y, float w, float h)
        {
            RectTransform wrapper = UITheme.NewRect(name, parent);
            UITheme.At(wrapper, anchor, x, y, w, h);
            return wrapper;
        }

        private static T Fit<T>(T component) where T : Component
        {
            UITheme.Stretch((RectTransform)component.transform);
            return component;
        }

        private static UIPop PopIn(Component target, float delay, Vector2 slide = default, float duration = 0.55f, float from = 0.7f)
        {
            UIPop pop = target.gameObject.AddComponent<UIPop>();
            pop.Delay = delay;
            pop.SlideFrom = slide;
            pop.Duration = duration;
            pop.FromScale = from;
            return pop;
        }

        // ---------------------------------------------------------------- logo

        private static readonly CandyStyle[] LogoTop =
        {
            new CandyStyle("#FF9BD8", "#FF3FA6", "#B3146F", "#3A1290"),
            new CandyStyle("#FFC36B", "#FF8A1F", "#B94700", "#3A1290"),
            new CandyStyle("#FFF07A", "#FFC400", "#C46A00", "#3A1290"),
            new CandyStyle("#9BF8B8", "#2BD968", "#11803C", "#3A1290"),
            new CandyStyle("#8ED8FF", "#2A9BFF", "#0F5DB8", "#3A1290"),
            new CandyStyle("#C7A8FF", "#8B5CFF", "#4A22B8", "#3A1290")
        };

        private static readonly CandyStyle[] LogoBottom =
        {
            new CandyStyle("#7BFFF0", "#19D3C5", "#07857C", "#3A1290"),
            new CandyStyle("#FF9BD8", "#FF3FA6", "#B3146F", "#3A1290"),
            new CandyStyle("#FFF07A", "#FFC400", "#C46A00", "#3A1290"),
            new CandyStyle("#FFC36B", "#FF8A1F", "#B94700", "#3A1290")
        };

        /// <summary>The CHROMA / HIDE wordmark: one bobbing, gradient-filled, outlined tile per letter.</summary>
        private RectTransform BuildLogo(Transform parent, float scale, bool centered)
        {
            RectTransform logo = UITheme.NewRect("logo", parent);
            string[] rows = { "CHROMA", "HIDE" };
            CandyStyle[][] palettes = { LogoTop, LogoBottom };
            int[] sizes = { Mathf.RoundToInt(150f * scale), Mathf.RoundToInt(196f * scale) };
            float[] widths = new float[2];
            float[] heights = { 138f * scale, 170f * scale };
            float totalHeight = heights[0] + heights[1] - 22f * scale;
            float maxWidth = 0f;
            List<RectTransform>[] rowRects = { new List<RectTransform>(), new List<RectTransform>() };
            List<float>[] letterWidth = { new List<float>(), new List<float>() };

            for (int r = 0; r < rows.Length; r++)
            {
                float x = 0f;
                for (int i = 0; i < rows[r].Length; i++)
                {
                    CandyStyle style = palettes[r][i % palettes[r].Length];
                    Text letter = UITheme.NewText("letter", logo, rows[r][i].ToString(), sizes[r], Color.white, UITheme.Logo, TextAnchor.MiddleCenter);
                    UIStroke stroke = UITheme.AddStroke(letter, style.Stroke, 10f * scale * (sizes[r] / 150f > 1.2f ? 1.08f : 1f), new Color(0.1f, 0.03f, 0.35f, 0.5f), new Vector2(0f, -11f * scale), 14);
                    stroke.Gradient = true;
                    stroke.Top = style.Top;
                    stroke.Bottom = style.Bottom;
                    float w = letter.preferredWidth + 6f * scale;
                    RectTransform lr = letter.rectTransform;
                    lr.anchorMin = lr.anchorMax = lr.pivot = new Vector2(0f, 1f);
                    lr.sizeDelta = new Vector2(w, heights[r]);
                    rowRects[r].Add(lr);
                    letterWidth[r].Add(w);
                    x += w - 4f * scale;
                }
                widths[r] = x;
                maxWidth = Mathf.Max(maxWidth, x);
            }

            float rowY = 0f;
            for (int r = 0; r < rows.Length; r++)
            {
                float startX = centered ? 15f * scale + (maxWidth - widths[r]) * 0.5f : (r == 1 ? 18f * scale : 0f);
                float x = startX;
                for (int i = 0; i < rowRects[r].Count; i++)
                {
                    rowRects[r][i].anchoredPosition = new Vector2(x, -rowY);
                    UIIdle idle = rowRects[r][i].gameObject.AddComponent<UIIdle>();
                    idle.Move = new Vector2(0f, 9f * scale);
                    idle.Rotate = 2.6f;
                    idle.Speed = 0.42f;
                    idle.Phase = i * 0.8f + r * 1.7f;
                    idle.Rebase();
                    x += letterWidth[r][i] - 4f * scale;
                }
                rowY += heights[r] - 22f * scale;
            }
            logo.sizeDelta = new Vector2(maxWidth + 30f * scale, totalHeight + 20f * scale);
            logo.pivot = centered ? new Vector2(0.5f, 1f) : new Vector2(0f, 1f);
            return logo;
        }

        // ---------------------------------------------------------------- loading

        private Text loadingLabel;
        private UIBar loadingBar;

        private void BuildLoading()
        {
            loadingScreen = MakeScreen("Loading");

            Image sky = UITheme.NewImage("sky", loadingScreen.transform, null, Color.white);
            UITheme.Stretch(sky.rectTransform);
            sky.raycastTarget = true;
            sky.gameObject.AddComponent<UIGradient>().Set(MathX.Hex("#5B2BE0"), MathX.Hex("#FF5FA8"));

            GameObject bgGo = new GameObject("painted mansion backdrop", typeof(RectTransform), typeof(RawImage), typeof(CoverTexture));
            bgGo.transform.SetParent(loadingScreen.transform, false);
            RawImage bg = bgGo.GetComponent<RawImage>();
            bgGo.GetComponent<CoverTexture>().cropBias = new Vector2(0.66f, 0.5f);
            bg.texture = Resources.Load<Texture2D>("UI/loading-mansion");
            bg.color = new Color(1f, 1f, 1f, 0.2f);
            bg.raycastTarget = false;
            UITheme.Stretch((RectTransform)bgGo.transform);

            Image glow = UITheme.NewImage("glow", loadingScreen.transform, UISprites.SoftCircle(), new Color(1f, 0.85f, 0.4f, 0.4f));
            UITheme.At(glow.rectTransform, TextAnchor.MiddleCenter, 0f, 120f, 1500f, 1100f);
            UIBackdrop.Create((RectTransform)loadingScreen.transform, 16, UITheme.Confetti, 11u, 50f, 170f, 0.3f);

            RectTransform logo = BuildLogo(loadingScreen.transform, 1.06f, true);
            UITheme.At(logo, TextAnchor.UpperCenter, 0f, 130f, logo.sizeDelta.x, logo.sizeDelta.y);
            PopIn(logo, 0f, new Vector2(0f, 60f), 0.7f, 0.5f);

            loadingBar = UIBar.Create("progress", loadingScreen.transform, new Vector2(820f, 52f), UITheme.Yellow, new Color(0.12f, 0.05f, 0.4f, 0.55f));
            UITheme.At(loadingBar, TextAnchor.LowerCenter, 0f, 190f, 820f, 52f);
            loadingBar.Set(0f, true);

            loadingLabel = UITheme.Heading("label", loadingScreen.transform, "Preparing the mansion", 44, Color.white, MathX.Hex("#3A1290"));
            UITheme.At(loadingLabel.rectTransform, TextAnchor.LowerCenter, 0f, 262f, 1200f, 64f);

            Text footer = UITheme.Caption("footer", loadingScreen.transform, "PAINT  ·  HIDE  ·  SURVIVE", 30, new Color(1f, 1f, 1f, 0.9f));
            UITheme.At(footer.rectTransform, TextAnchor.LowerCenter, 0f, 80f, 1200f, 44f);
            UITheme.AddStroke(footer, MathX.Hex("#4B1AA8"), 3f, Color.clear, Vector2.zero, 8);
        }

        public void SetLoading(float progress, string label)
        {
            if (loadingBar != null) loadingBar.Set(Mathf.Clamp01(progress));
            if (loadingLabel != null && label != null) loadingLabel.text = label;
        }

        // ---------------------------------------------------------------- toast

        private Image toastDot;

        private void BuildToast()
        {
            RectTransform glass = UITheme.NewGlass("toast", content, new Vector2(880f, 104f), 52f, 0.94f);
            UITheme.At(glass, TextAnchor.UpperCenter, 0f, 214f, 880f, 104f);
            toastObject = glass.gameObject;
            toastDot = UITheme.NewImage("star", glass, UISprites.Star(), UITheme.Sun);
            UITheme.At(toastDot.rectTransform, TextAnchor.MiddleLeft, 26f, 2f, 56f, 56f);
            toastText = UITheme.Heading("text", glass, "", 40, Color.white, MathX.Hex("#1A0D55"), TextAnchor.MiddleLeft, 4f, false);
            UITheme.Stretch(toastText.rectTransform, 100f, 30f, 0f, 4f);
            toastText.horizontalOverflow = HorizontalWrapMode.Wrap;
            toastObject.SetActive(false);
        }

        public void ShowToast(string message, float seconds = 2.2f)
        {
            if (toastObject == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            if (string.IsNullOrEmpty(message))
            {
                toastObject.SetActive(false);
                return;
            }
            toastRoutine = StartCoroutine(ToastRoutine(message, seconds));
        }

        private IEnumerator ToastRoutine(string message, float seconds)
        {
            toastObject.SetActive(true);
            toastObject.transform.SetAsLastSibling();
            toastText.text = message;
            RectTransform rect = (RectTransform)toastObject.transform;
            float width = Mathf.Clamp(toastText.preferredWidth + 170f, 480f, 1280f);
            rect.sizeDelta = new Vector2(width, 104f);
            CanvasGroup group = toastObject.GetComponent<CanvasGroup>();
            if (group == null) group = toastObject.AddComponent<CanvasGroup>();
            float rest = -214f;
            float t = 0f;
            while (t < 0.38f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.38f);
                group.alpha = Mathf.Clamp01(k * 3f);
                rect.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, UIEase.OutBack(k, 2f));
                rect.anchoredPosition = new Vector2(0f, rest + 50f * (1f - UIEase.OutCubic(k)));
                yield return null;
            }
            group.alpha = 1f;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = new Vector2(0f, rest);
            yield return new WaitForSecondsRealtime(seconds);
            t = 0f;
            while (t < 0.3f)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / 0.3f);
                group.alpha = 1f - k;
                rect.anchoredPosition = new Vector2(0f, rest + 26f * k);
                yield return null;
            }
            toastObject.SetActive(false);
        }
    }

    public sealed class CoverTexture : MonoBehaviour
    {
        public Vector2 cropBias = new Vector2(0.5f, 0.5f);
        private RawImage image;
        private RectTransform rect;

        private void Awake()
        {
            image = GetComponent<RawImage>();
            rect = (RectTransform)transform;
        }

        private void OnRectTransformDimensionsChange()
        {
            Apply();
        }

        private void LateUpdate()
        {
            Apply();
        }

        private void Apply()
        {
            if (image == null || image.texture == null || rect == null) return;
            float width = rect.rect.width;
            float height = rect.rect.height;
            if (width <= 1f || height <= 1f) return;
            float targetAspect = width / height;
            float textureAspect = (float)image.texture.width / image.texture.height;
            Rect uv = new Rect(0f, 0f, 1f, 1f);
            if (targetAspect > textureAspect)
            {
                uv.height = textureAspect / targetAspect;
                uv.y = (1f - uv.height) * Mathf.Clamp01(cropBias.y);
            }
            else
            {
                uv.width = targetAspect / textureAspect;
                uv.x = (1f - uv.width) * Mathf.Clamp01(cropBias.x);
            }
            image.uvRect = uv;
        }
    }
}
