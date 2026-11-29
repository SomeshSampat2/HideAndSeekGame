using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChromaHide
{
    public static class UITheme
    {
        public static readonly Color Ink = MathX.Hex("#060B14");
        public static readonly Color InkSoft = MathX.Hex("#0D1624");
        public static readonly Color Cream = MathX.Hex("#F3F7FB");
        public static readonly Color Muted = MathX.Hex("#94A5BA");
        public static readonly Color Primary = MathX.Hex("#42E8FF");
        public static readonly Color PrimaryBright = MathX.Hex("#A7F6FF");
        public static readonly Color PrimaryDeep = MathX.Hex("#075F72");
        public static readonly Color Gold = MathX.Hex("#FFC95A");
        public static readonly Color GoldBright = MathX.Hex("#FFE59A");
        public static readonly Color GoldDeep = MathX.Hex("#8F5E10");
        public static readonly Color Emerald = MathX.Hex("#2EE6A7");
        public static readonly Color Crimson = MathX.Hex("#FF5F7E");
        public static readonly Color Alert = MathX.Hex("#FF9F5A");
        public static readonly Color Violet = MathX.Hex("#8B5CF6");
        public static readonly Color Magenta = MathX.Hex("#F452C4");
        public static readonly Color Sky = MathX.Hex("#45C6FF");
        public static readonly Color Lime = MathX.Hex("#C4F35B");
        public static readonly Color Panel = new Color(0.04f, 0.075f, 0.13f, 0.9f);
        public static readonly Color PanelLight = new Color(0.07f, 0.115f, 0.19f, 0.92f);
        public static readonly Color PanelDeep = new Color(0.018f, 0.038f, 0.07f, 0.94f);
        public static readonly Color ButtonGhost = new Color(0.09f, 0.14f, 0.22f, 0.94f);
        public static readonly Color Edge = new Color(0.26f, 0.91f, 1f, 0.13f);
        public static readonly Color Rule = new Color(1f, 1f, 1f, 0.12f);
        public static readonly Color Shadow = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color SliderTrack = new Color(0.11f, 0.17f, 0.26f, 0.96f);

        public static Font Logo;
        public static Font Display;
        public static Font Serif;
        public static Font Body;
        public static Font BodyBold;
        public static Font BodyBlack;

        public static Sprite PanelSprite;
        public static Sprite PanelSoftSprite;
        public static Sprite ButtonSprite;
        public static Sprite PillSprite;
        public static Sprite CircleSprite;
        public static Sprite RingSprite;
        public static Sprite SoftCircleSprite;
        public static Sprite VignetteSprite;
        public static Sprite LineSprite;
        public static Sprite DiamondSprite;
        public static Sprite GradientSprite;
        public static Sprite LeftFadeSprite;
        public static Sprite RightFadeSprite;
        public static Sprite SliderTrackSprite;

        private static bool ready;

        public static void Init()
        {
            if (ready) return;
            ready = true;

            Serif = Resources.Load<Font>("Fonts/Cinzel");
            Display = Resources.Load<Font>("Fonts/BebasNeue-Regular");
            Logo = Resources.Load<Font>("Fonts/LuckiestGuy-Regular");
            Body = Resources.Load<Font>("Fonts/Lato-Regular");
            BodyBold = Resources.Load<Font>("Fonts/Lato-Bold");
            BodyBlack = Resources.Load<Font>("Fonts/Lato-Black");
            if (Display == null) Display = Serif;
            if (Logo == null) Logo = Display;
            if (Serif == null) Serif = BodyBlack;
            if (Body == null) Body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (BodyBold == null) BodyBold = Body;
            if (BodyBlack == null) BodyBlack = BodyBold;
            if (Display == null) Display = BodyBlack;
            if (Logo == null) Logo = Display;

            Shader fontShader = Shader.Find("ChromaHide/UIFont");
            if (fontShader != null)
            {
                foreach (Font font in new[] { Logo, Display, Serif, Body, BodyBold, BodyBlack })
                {
                    if (font == null || font.material == null) continue;
                    Texture texture = font.material.mainTexture;
                    float useLum = 0f;
                    if (texture is Texture2D tex2d)
                    {
                        useLum = 0f;
                    }
                    font.material.shader = fontShader;
                    font.material.SetFloat("_UseLuminance", useLum);
                }
            }

            PanelSprite = RoundedSprite(64, 16, 6);
            PanelSoftSprite = RoundedSprite(64, 22, 10);
            ButtonSprite = RoundedSprite(64, 10, 3);
            PillSprite = RoundedSprite(48, 12, 4);
            CircleSprite = CircleTexture(128);
            RingSprite = RingTexture(128, 5f);
            SoftCircleSprite = SoftCircle(128);
            VignetteSprite = Vignette(256);
            LineSprite = SolidSprite();
            DiamondSprite = Diamond(64);
            GradientSprite = Gradient(4, 64);
            LeftFadeSprite = LeftFade(256);
            RightFadeSprite = RightFade(256);
            SliderTrackSprite = Capsule(96, 16);
        }

        private static Sprite RoundedSprite(int size, int radius, int border)
        {
            PixelCanvas canvas = TextureFactory.RoundedRect(size, radius, Color.white, Color.white, 1);
            Texture2D tex = canvas.ToTexture("ui_round", false);
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius + 2, radius + 2, radius + 2, radius + 2));
        }

        private static Sprite Capsule(int width, int height)
        {
            PixelCanvas canvas = new PixelCanvas(width, height, Color.clear);
            float radius = height * 0.5f;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float cx = Mathf.Clamp(x, radius, width - radius);
                float dx = x - cx;
                float dy = y - radius;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((radius - 0.8f - d) * 1.8f);
                canvas.Set(x, y, new Color(1f, 1f, 1f, a));
            }
            return Sprite.Create(canvas.ToTexture("ui_capsule", false), new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite CircleTexture(int size)
        {
            PixelCanvas canvas = new PixelCanvas(size, size, new Color(0, 0, 0, 0));
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                float a = Mathf.Clamp01((1f - d) * half * 0.5f);
                canvas.Set(x, y, new Color(1f, 1f, 1f, a));
            }
            return Sprite.Create(canvas.ToTexture("ui_circle", false), new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite SoftCircle(int size)
        {
            PixelCanvas canvas = TextureFactory.SoftCircle(size);
            return Sprite.Create(canvas.ToTexture("ui_soft_circle", false), new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite RingTexture(int size, float thickness)
        {
            PixelCanvas canvas = new PixelCanvas(size, size, new Color(0, 0, 0, 0));
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half));
                float a = Mathf.Clamp01((half - 2f - d) / 1.5f) * Mathf.Clamp01((d - (half - thickness - 2f)) / 1.5f);
                canvas.Set(x, y, new Color(1f, 1f, 1f, a));
            }
            return Sprite.Create(canvas.ToTexture("ui_ring", false), new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite Vignette(int size)
        {
            PixelCanvas canvas = new PixelCanvas(size, size, new Color(0, 0, 0, 0));
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                float a = Mathf.SmoothStep(0.35f, 1.05f, d) * 0.9f;
                canvas.Set(x, y, new Color(0.01f, 0.018f, 0.045f, a));
            }
            return Sprite.Create(canvas.ToTexture("ui_vignette", false), new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite SolidSprite()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite Diamond(int size)
        {
            PixelCanvas canvas = new PixelCanvas(size, size, new Color(0, 0, 0, 0));
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Abs(x - half) + Mathf.Abs(y - half);
                float a = Mathf.Clamp01((half - d) / 3f);
                canvas.Set(x, y, new Color(1f, 1f, 1f, a));
            }
            return Sprite.Create(canvas.ToTexture("ui_diamond", false), new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite Gradient(int width, int height)
        {
            PixelCanvas canvas = TextureFactory.VerticalGradient(width, height, new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0f));
            return Sprite.Create(canvas.ToTexture("ui_gradient", false), new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite LeftFade(int width)
        {
            PixelCanvas canvas = new PixelCanvas(width, 8, Color.clear);
            for (int x = 0; x < width; x++)
            {
                float t = x / (float)(width - 1);
                float a = Mathf.SmoothStep(0f, 1f, 1f - t) * 0.92f;
                for (int y = 0; y < 8; y++) canvas.Set(x, y, new Color(0.018f, 0.045f, 0.085f, a));
            }
            return Sprite.Create(canvas.ToTexture("ui_left_fade", false), new Rect(0, 0, width, 8), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite RightFade(int width)
        {
            PixelCanvas canvas = new PixelCanvas(width, 8, Color.clear);
            for (int x = 0; x < width; x++)
            {
                float t = x / (float)(width - 1);
                float a = Mathf.SmoothStep(0f, 1f, t) * 0.94f;
                for (int y = 0; y < 8; y++) canvas.Set(x, y, new Color(0.014f, 0.034f, 0.072f, a));
            }
            return Sprite.Create(canvas.ToTexture("ui_right_fade", false), new Rect(0, 0, width, 8), new Vector2(0.5f, 0.5f), 100f);
        }

        public static RectTransform NewRect(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        public static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.type = sprite != null && sprite.border.sqrMagnitude > 0f ? Image.Type.Sliced : Image.Type.Simple;
            image.raycastTarget = false;
            return image;
        }

        public static Text NewText(string name, Transform parent, string text, int size, Color color, Font font,
            TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            RectTransform rect = NewRect(name, parent);
            Text label = rect.gameObject.AddComponent<Text>();
            label.text = text;
            label.font = font != null ? font : Body;
            label.fontSize = size;
            label.color = color;
            label.alignment = anchor;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            label.supportRichText = true;
            if (label.font != null && label.font.material != null) label.material = label.font.material;
            return label;
        }

        public static void Place(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 anchoredPos, Vector2 size)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        public static Button NewButton(string name, Transform parent, string label, int fontSize, Vector2 size, Color fill,
            Color textColor, Color borderColor, bool bold = true, Font font = null, TextAnchor labelAnchor = TextAnchor.MiddleCenter)
        {
            RectTransform rect = NewRect(name, parent);
            rect.sizeDelta = size;
            Image bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = ButtonSprite;
            bg.type = Image.Type.Sliced;
            bg.color = fill;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            Shadow shadow = bg.gameObject.AddComponent<Shadow>();
            shadow.effectColor = Deep(fill);
            shadow.effectDistance = new Vector2(0f, -7f);
            shadow.useGraphicAlpha = true;

            Image bottomEdge = NewImage("bottom edge", rect, LineSprite, Deep(fill, 0.72f));
            bottomEdge.rectTransform.anchorMin = new Vector2(0f, 0f);
            bottomEdge.rectTransform.anchorMax = new Vector2(1f, 0f);
            bottomEdge.rectTransform.pivot = new Vector2(0.5f, 0f);
            bottomEdge.rectTransform.anchoredPosition = new Vector2(0f, 3f);
            bottomEdge.rectTransform.sizeDelta = new Vector2(-14f, 3f);

            Image gloss = NewImage("gloss", rect, GradientSprite, new Color(1f, 1f, 1f, 0.09f));
            Stretch(gloss.rectTransform, 2f, 2f, 2f, 2f);
            Image topGlint = NewImage("top glint", rect, LineSprite, new Color(1f, 1f, 1f, 0.18f));
            topGlint.rectTransform.anchorMin = new Vector2(0f, 1f);
            topGlint.rectTransform.anchorMax = new Vector2(1f, 1f);
            topGlint.rectTransform.pivot = new Vector2(0.5f, 1f);
            topGlint.rectTransform.anchoredPosition = new Vector2(0f, -3f);
            topGlint.rectTransform.sizeDelta = new Vector2(-18f, 2f);

            Text text = NewText("label", rect, label, fontSize, textColor, font != null ? font : (bold ? BodyBold : Body), labelAnchor);
            Stretch(text.rectTransform, 10f, 10f, 2f, 2f);
            UIButtonFeel feel = rect.gameObject.AddComponent<UIButtonFeel>();
            feel.Configure(rect, fill);
            return button;
        }

        public static Button NewFlatButton(string name, Transform parent, string label, int fontSize, Vector2 size, Color fill,
            Color textColor, Color borderColor, bool bold = true, Font font = null, TextAnchor labelAnchor = TextAnchor.MiddleCenter)
        {
            RectTransform rect = NewRect(name, parent);
            rect.sizeDelta = size;
            Image bg = rect.gameObject.AddComponent<Image>();
            bg.sprite = PanelSoftSprite;
            bg.type = Image.Type.Sliced;
            bg.color = fill;
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = bg;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.1f, 1.1f, 1.1f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.06f;
            button.colors = colors;

            if (borderColor.a > 0.001f)
            {
                Image edge = NewImage("flat edge", rect, LineSprite, borderColor);
                edge.rectTransform.anchorMin = new Vector2(0f, 0f);
                edge.rectTransform.anchorMax = new Vector2(1f, 0f);
                edge.rectTransform.pivot = new Vector2(0.5f, 0f);
                edge.rectTransform.anchoredPosition = Vector2.zero;
                edge.rectTransform.sizeDelta = new Vector2(-8f, 2f);
                edge.raycastTarget = false;
            }

            Text text = NewText("label", rect, label, fontSize, textColor, font != null ? font : (bold ? BodyBold : Body), labelAnchor);
            Stretch(text.rectTransform, 10f, 10f, 2f, 2f);
            UIButtonFeel feel = rect.gameObject.AddComponent<UIButtonFeel>();
            feel.Configure(rect, fill);
            return button;
        }

        public static Color Deep(Color c, float amount = 0.62f)
        {
            Color deep = Color.Lerp(c, new Color(Ink.r, Ink.g, Ink.b, 1f), amount);
            deep.a = Mathf.Max(c.a, 0.85f);
            return deep;
        }

        public static Color WithAlpha(Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }

        public static Color Scrim(float alpha)
        {
            Color c = Ink;
            c.a = alpha;
            return c;
        }

        public static void AddShadow(Graphic graphic, Color color, Vector2 distance)
        {
            Shadow shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
            shadow.useGraphicAlpha = true;
        }

        public static void AddOutline(Graphic graphic, Color color, Vector2 distance)
        {
            Outline outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }

        public static Image NewPill(string name, Transform parent, string text, int fontSize, Color fill, Color textColor, Color border)
        {
            Image pill = NewImage(name, parent, PillSprite, fill);
            pill.type = Image.Type.Sliced;
            Text label = NewText("label", pill.transform, text, fontSize, textColor, BodyBold);
            Stretch(label.rectTransform, 16f, 16f, 0f, 0f);
            return pill;
        }

        public static Slider NewSlider(string name, Transform parent, Vector2 size, Color fillColor)
        {
            RectTransform rect = NewRect(name, parent);
            rect.sizeDelta = size;
            float trackHeight = Mathf.Clamp(size.y * 0.24f, 6f, 9f);
            float handleSize = Mathf.Clamp(size.y - 8f, 22f, 28f);

            Image hitZone = NewImage("hit zone", rect, LineSprite, new Color(1f, 1f, 1f, 0.01f));
            Stretch(hitZone.rectTransform);
            hitZone.raycastTarget = true;

            Image track = NewImage("track", rect, SliderTrackSprite, SliderTrack);
            track.type = Image.Type.Simple;
            track.raycastTarget = true;
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            track.rectTransform.anchoredPosition = Vector2.zero;
            track.rectTransform.sizeDelta = new Vector2(0f, trackHeight);
            AddShadow(track, new Color(0f, 0f, 0f, 0.34f), new Vector2(0f, -2f));

            Image trackSheen = NewImage("sheen", track.transform, GradientSprite, new Color(1f, 1f, 1f, 0.075f));
            Stretch(trackSheen.rectTransform, 1f, 1f, 0f, 1f);

            RectTransform fillArea = NewRect("fillArea", rect);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.anchoredPosition = Vector2.zero;
            fillArea.sizeDelta = new Vector2(-handleSize, trackHeight);
            Image fill = NewImage("fill", fillArea, SliderTrackSprite, fillColor);
            fill.type = Image.Type.Simple;
            Stretch(fill.rectTransform);
            Image fillSheen = NewImage("sheen", fill.transform, GradientSprite, new Color(1f, 1f, 1f, 0.18f));
            Stretch(fillSheen.rectTransform, 1f, 1f, 0f, 1f);

            RectTransform handleArea = NewRect("handleArea", rect);
            Stretch(handleArea, handleSize * 0.5f, handleSize * 0.5f, 0f, 0f);
            Image handle = NewImage("handle", handleArea, LineSprite, new Color(1f, 1f, 1f, 0.01f));
            handle.raycastTarget = true;
            handle.rectTransform.sizeDelta = new Vector2(handleSize, 0f);

            Image knob = NewImage("knob", handle.transform, CircleSprite, Cream);
            knob.raycastTarget = false;
            knob.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            knob.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            knob.rectTransform.anchoredPosition = Vector2.zero;
            knob.rectTransform.sizeDelta = new Vector2(handleSize, handleSize);
            AddShadow(knob, new Color(0f, 0f, 0f, 0.42f), new Vector2(0f, -3f));

            Image halo = NewImage("halo", knob.transform, SoftCircleSprite, new Color(fillColor.r, fillColor.g, fillColor.b, 0.18f));
            halo.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            halo.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            halo.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            halo.rectTransform.anchoredPosition = Vector2.zero;
            halo.rectTransform.sizeDelta = new Vector2(handleSize + 18f, handleSize + 18f);
            halo.transform.SetAsFirstSibling();

            Image rim = NewImage("rim", knob.transform, RingSprite, new Color(fillColor.r, fillColor.g, fillColor.b, 0.78f));
            Stretch(rim.rectTransform, 1f, 1f, 1f, 1f);
            Image core = NewImage("core", knob.transform, CircleSprite, new Color(fillColor.r, fillColor.g, fillColor.b, 0.95f));
            core.rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
            core.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            core.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            core.rectTransform.anchoredPosition = Vector2.zero;
            core.rectTransform.sizeDelta = new Vector2(9f, 9f);

            Slider slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = knob;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.5f;
            slider.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = slider.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.9f, 0.96f, 1f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            slider.colors = colors;

            ModernSliderFeedback feedback = rect.gameObject.AddComponent<ModernSliderFeedback>();
            feedback.Configure(knob.rectTransform, halo, fillColor);
            slider.onValueChanged.AddListener(_ => feedback.Pulse());
            return slider;
        }

        public static Image NewPanel(string name, Transform parent, Color color, bool border = true)
        {
            Image panel = NewImage(name, parent, PanelSprite, color);
            if (border)
            {
                Image edge = NewImage("gold edge", panel.transform, PanelSprite, Edge);
                Stretch(edge.rectTransform, -1.5f, -1.5f, -1.5f, -1.5f);
                edge.type = Image.Type.Sliced;
                edge.fillCenter = false;
                edge.transform.SetAsFirstSibling();
                Image inner = NewImage("panel fill", panel.transform, PanelSprite, color);
                Stretch(inner.rectTransform, 1.5f, 1.5f, 1.5f, 1.5f);
                panel.color = new Color(1f, 1f, 1f, 1f);
                panel.sprite = PanelSprite;
                panel.color = color;
                inner.gameObject.SetActive(false);
            }
            return panel;
        }

        public static string Spaced(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            char[] chars = new char[text.Length * 2 - 1];
            for (int i = 0; i < text.Length; i++)
            {
                chars[i * 2] = text[i];
                if (i < text.Length - 1) chars[i * 2 + 1] = '\u2009';
            }
            return new string(chars);
        }
    }

    public class UIButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        private RectTransform rect;
        private Color baseColor;
        private bool hover;
        private bool down;
        private float amount;
        private float clickPulse;

        public void Configure(RectTransform target, Color color)
        {
            rect = target;
            baseColor = color;
        }

        public void OnPointerEnter(PointerEventData eventData) { hover = true; }
        public void OnPointerExit(PointerEventData eventData) { hover = false; down = false; }
        public void OnPointerDown(PointerEventData eventData) { down = true; clickPulse = 1f; }
        public void OnPointerUp(PointerEventData eventData) { down = false; }

        private void Update()
        {
            if (rect == null) return;
            float target = down ? 1f : hover ? 0.58f : 0f;
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime * 8.5f);
            clickPulse = Mathf.MoveTowards(clickPulse, 0f, Time.unscaledDeltaTime * 5.5f);
            float scale = 1f + amount * 0.018f - (down ? 0.025f : 0f) + Mathf.Sin(clickPulse * Mathf.PI) * 0.018f;
            rect.localScale = Vector3.one * scale;
            float tilt = down ? -0.4f : hover ? 0.35f : 0f;
            rect.localRotation = Quaternion.Euler(0f, 0f, tilt * amount);
        }

        private void OnDisable()
        {
            if (rect != null)
            {
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
            }
            hover = false;
            down = false;
            amount = 0f;
            clickPulse = 0f;
        }
    }

    public class ModernSliderFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
    {
        private RectTransform handle;
        private Image halo;
        private Color accent;
        private bool pressed;
        private bool selected;
        private float emphasis;
        private float pulse;

        public void Configure(RectTransform handleTransform, Image haloImage, Color accentColor)
        {
            handle = handleTransform;
            halo = haloImage;
            accent = accentColor;
        }

        public void Pulse()
        {
            pulse = 1f;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            pressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            pressed = false;
        }

        public void OnSelect(BaseEventData eventData)
        {
            selected = true;
        }

        public void OnDeselect(BaseEventData eventData)
        {
            selected = false;
        }

        private void Update()
        {
            float target = pressed || selected ? 1f : 0f;
            emphasis = Mathf.MoveTowards(emphasis, target, Time.unscaledDeltaTime * 8f);
            pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 4f);
            float amount = Mathf.Max(emphasis, pulse * 0.65f);
            if (handle != null) handle.localScale = Vector3.one * Mathf.Lerp(1f, 1.12f, amount);
            if (halo != null)
            {
                Color c = accent;
                c.a = Mathf.Lerp(0.14f, 0.38f, amount);
                halo.color = c;
            }
        }

        private void OnDisable()
        {
            pressed = false;
            selected = false;
            emphasis = 0f;
            pulse = 0f;
            if (handle != null) handle.localScale = Vector3.one;
        }
    }

    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rect;
        private Rect lastSafe;

        private void Awake()
        {
            rect = GetComponent<RectTransform>();
            Apply();
        }

        private void Update()
        {
            if (Screen.safeArea != lastSafe) Apply();
        }

        private void Apply()
        {
            lastSafe = Screen.safeArea;
            Rect safe = lastSafe;
            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x /= Screen.width;
            min.y /= Screen.height;
            max.x /= Screen.width;
            max.y /= Screen.height;
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }

    public class UIIntro : MonoBehaviour
    {
        public float Delay;
        public float Duration = 0.32f;
        public float OffsetX = -44f;
        public float StartAlpha;

        private CanvasGroup group;
        private RectTransform rect;
        private Vector2 rest;
        private float clock;
        private bool running;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            rect = GetComponent<RectTransform>();
            if (rect != null) rest = rect.anchoredPosition;
        }

        private void OnEnable()
        {
            if (group == null) Awake();
            clock = -Delay;
            running = true;
            group.alpha = StartAlpha;
            if (rect != null) rect.anchoredPosition = rest + new Vector2(OffsetX, 0f);
        }

        private void Update()
        {
            if (!running || group == null) return;
            clock += Time.unscaledDeltaTime;
            float t = Duration <= 0f ? 1f : Mathf.Clamp01(clock / Duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            group.alpha = Mathf.Lerp(StartAlpha, 1f, eased);
            if (rect != null) rect.anchoredPosition = Vector2.Lerp(rest + new Vector2(OffsetX, 0f), rest, eased);
            if (t >= 1f) running = false;
        }
    }
}
