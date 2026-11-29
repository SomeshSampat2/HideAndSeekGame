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
        public Action OnPoseOpen;
        public Action OnCrouch;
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
            scaler.matchWidthOrHeight = 0.5f;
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

            SetState(GameState.Boot);
        }

        public void SetState(GameState state)
        {
            State = state;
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

        public void ShowToast(string message, float seconds = 2.2f)
        {
            if (toastObject == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message, seconds));
        }

        private IEnumerator ToastRoutine(string message, float seconds)
        {
            toastObject.SetActive(true);
            toastText.text = message;
            CanvasGroup group = toastObject.GetComponent<CanvasGroup>();
            if (group == null) group = toastObject.AddComponent<CanvasGroup>();
            float t = 0f;
            while (t < 0.25f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / 0.25f);
                yield return null;
            }
            group.alpha = 1f;
            yield return new WaitForSecondsRealtime(seconds);
            t = 0f;
            while (t < 0.4f)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = 1f - Mathf.Clamp01(t / 0.4f);
                yield return null;
            }
            toastObject.SetActive(false);
        }

        private void BuildLoading()
        {
            loadingScreen = MakeScreen("Loading");

            GameObject bgGo = new GameObject("painted mansion backdrop", typeof(RectTransform), typeof(RawImage), typeof(CoverTexture));
            bgGo.transform.SetParent(loadingScreen.transform, false);
            RawImage bg = bgGo.GetComponent<RawImage>();
            bgGo.GetComponent<CoverTexture>().cropBias = new Vector2(0.66f, 0.5f);
            bg.texture = Resources.Load<Texture2D>("UI/loading-mansion");
            bg.color = Color.white;
            bg.raycastTarget = true;
            UITheme.Stretch((RectTransform)bgGo.transform);

            Image shade = UITheme.NewImage("readability shade", loadingScreen.transform, null, new Color(0.004f, 0.008f, 0.022f, 0.30f));
            UITheme.Stretch(shade.rectTransform);
            shade.raycastTarget = false;

            Image floorShade = UITheme.NewImage("lower vignette", loadingScreen.transform, UITheme.SoftCircleSprite, new Color(0f, 0f, 0f, 0.24f));
            UITheme.Place(floorShade.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, -160f), new Vector2(1900f, 720f));
            floorShade.raycastTarget = false;

            Image titleGlow = UITheme.NewImage("title glow", loadingScreen.transform, UITheme.SoftCircleSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.12f));
            UITheme.Place(titleGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 52f), new Vector2(900f, 360f));
            titleGlow.raycastTarget = false;

            Text title = UITheme.NewText("title", loadingScreen.transform, "CHROMA HIDE", 78, UITheme.Cream, UITheme.Logo);
            UITheme.Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 74f), new Vector2(1000f, 110f));
            UITheme.AddShadow(title, new Color(0f, 0f, 0f, 0.5f), new Vector2(0f, -5f));

            Text sub = UITheme.NewText("sub", loadingScreen.transform, "Preparing the mansion", 20, UITheme.Muted, UITheme.Body);
            UITheme.Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(600f, 40f));
            loadingLabel = sub;

            Image barGlow = UITheme.NewImage("bar glow", loadingScreen.transform, UITheme.SoftCircleSprite, new Color(UITheme.Primary.r, UITheme.Primary.g, UITheme.Primary.b, 0.16f));
            UITheme.Place(barGlow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(560f, 92f));
            barGlow.raycastTarget = false;

            Image barBg = UITheme.NewImage("bar bg", loadingScreen.transform, UITheme.SliderTrackSprite, new Color(0.035f, 0.07f, 0.12f, 0.88f));
            UITheme.Place(barBg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(460f, 10f));
            loadingFill = UITheme.NewImage("bar fill", barBg.transform, UITheme.SliderTrackSprite, UITheme.Primary);
            UITheme.Place(loadingFill.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 8f));
            loadingFill.type = Image.Type.Filled;
            loadingFill.fillMethod = Image.FillMethod.Horizontal;
            loadingFill.fillOrigin = 0;
            loadingFill.fillAmount = 0f;

            Text footer = UITheme.NewText("footer", loadingScreen.transform, "Paint. Hide. Survive.", 16, new Color(UITheme.Muted.r, UITheme.Muted.g, UITheme.Muted.b, 0.76f), UITheme.Body);
            UITheme.Place(footer.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(800f, 30f));
        }

        private Text loadingLabel;
        private Image loadingFill;

        public void SetLoading(float progress, string label)
        {
            if (loadingFill != null) loadingFill.fillAmount = Mathf.Clamp01(progress);
            if (loadingLabel != null && label != null) loadingLabel.text = label;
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
            UpdateHudLive();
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
