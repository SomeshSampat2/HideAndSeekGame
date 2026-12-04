using UnityEngine;
using UnityEngine.UI;

namespace ChromaHide
{
    /// <summary>A glossy candy colour ramp: lit top, saturated bottom, a deep lip and an outline for text.</summary>
    [System.Serializable]
    public struct CandyStyle
    {
        public Color Top;
        public Color Bottom;
        public Color Deep;
        public Color Stroke;
        public Color Text;

        public CandyStyle(string top, string bottom, string deep, string stroke, string text = "#FFFFFF")
        {
            Top = MathX.Hex(top);
            Bottom = MathX.Hex(bottom);
            Deep = MathX.Hex(deep);
            Stroke = MathX.Hex(stroke);
            Text = MathX.Hex(text);
        }

        public Color Mid
        {
            get { return Color.Lerp(Top, Bottom, 0.5f); }
        }

        public CandyStyle WithText(Color text, Color stroke)
        {
            CandyStyle copy = this;
            copy.Text = text;
            copy.Stroke = stroke;
            return copy;
        }
    }

    public static class UITheme
    {
        // Structure: deep indigo for pills and dimmers, lavender cards, ink text on light.
        public static readonly Color Night = MathX.Hex("#1D1050");
        public static readonly Color NightSoft = MathX.Hex("#2D1A76");
        public static readonly Color Plum = MathX.Hex("#3B2191");
        public static readonly Color Lavender = MathX.Hex("#F6F1FF");
        public static readonly Color LavenderDeep = MathX.Hex("#E2D8FF");
        public static readonly Color LavenderEdge = MathX.Hex("#C9BAF7");
        public static readonly Color Ink = MathX.Hex("#2B1A6B");
        public static readonly Color InkSoft = MathX.Hex("#7466B0");
        public static readonly Color Cream = Color.white;
        public static readonly Color Muted = MathX.Hex("#BBAEF2");

        // Candy hues.
        public static readonly Color Sun = MathX.Hex("#FFD23F");
        public static readonly Color Tangerine = MathX.Hex("#FF8A1F");
        public static readonly Color Cherry = MathX.Hex("#FF4D6D");
        public static readonly Color Bubblegum = MathX.Hex("#FF4FB3");
        public static readonly Color Grape = MathX.Hex("#8B5CFF");
        public static readonly Color Ocean = MathX.Hex("#2FA8FF");
        public static readonly Color Aqua = MathX.Hex("#19D3C5");
        public static readonly Color Mint = MathX.Hex("#38E07D");
        public static readonly Color Lime = MathX.Hex("#B6F23B");

        public static readonly Color[] Confetti =
        {
            MathX.Hex("#FFD23F"), MathX.Hex("#FF4FB3"), MathX.Hex("#2FA8FF"), MathX.Hex("#38E07D"),
            MathX.Hex("#8B5CFF"), MathX.Hex("#FF8A1F"), MathX.Hex("#19D3C5"), MathX.Hex("#FF4D6D")
        };

        public static readonly CandyStyle Yellow = new CandyStyle("#FFE766", "#FFB400", "#C46A00", "#8A3F00");
        public static readonly CandyStyle Orange = new CandyStyle("#FFB04A", "#FF7A12", "#B94700", "#7D2A00");
        public static readonly CandyStyle Pink = new CandyStyle("#FF8AD1", "#FF3FA6", "#B3146F", "#6E0A44");
        public static readonly CandyStyle Purple = new CandyStyle("#B08CFF", "#7442F5", "#4A22B8", "#2B0F72");
        public static readonly CandyStyle Blue = new CandyStyle("#6FCBFF", "#2491F5", "#0F5DB8", "#093B78");
        public static readonly CandyStyle Teal = new CandyStyle("#6FF0E0", "#12BDB0", "#07857C", "#04524C");
        public static readonly CandyStyle Green = new CandyStyle("#8DF5AE", "#25CF63", "#11803C", "#0A4F25");
        public static readonly CandyStyle Red = new CandyStyle("#FF8FA3", "#F23A5C", "#A8102F", "#650719");
        public static readonly CandyStyle Glass = new CandyStyle("#FFFFFF", "#E9E0FF", "#B7A8EE", "#00000000", "#2B1A6B");
        public static readonly CandyStyle Dark = new CandyStyle("#5B3CD6", "#351E94", "#1A0D55", "#1A0D55");
        public static readonly CandyStyle Locked = new CandyStyle("#D8D0F0", "#BDB2E2", "#9488C4", "#00000000", "#8A7EC0");

        public static Font Logo;
        public static Font Display;
        public static Font Body;
        public static Font BodyBold;
        public static Font BodyBlack;

        private static bool ready;

        public static void Init()
        {
            if (ready) return;
            ready = true;

            Display = Resources.Load<Font>("Fonts/LilitaOne-Regular");
            Logo = Resources.Load<Font>("Fonts/LuckiestGuy-Regular");
            Body = Resources.Load<Font>("Fonts/Nunito-SemiBold");
            BodyBold = Resources.Load<Font>("Fonts/Nunito-ExtraBold");
            BodyBlack = Resources.Load<Font>("Fonts/Nunito-Black");
            if (Body == null) Body = Resources.Load<Font>("Fonts/Lato-Regular");
            if (Body == null) Body = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (BodyBold == null) BodyBold = Resources.Load<Font>("Fonts/Lato-Bold");
            if (BodyBold == null) BodyBold = Body;
            if (BodyBlack == null) BodyBlack = BodyBold;
            if (Display == null) Display = BodyBlack;
            if (Logo == null) Logo = Display;

            Shader fontShader = Shader.Find("ChromaHide/UIFont");
            if (fontShader != null)
            {
                foreach (Font font in new[] { Logo, Display, Body, BodyBold, BodyBlack })
                {
                    if (font == null || font.material == null) continue;
                    font.material.shader = fontShader;
                    font.material.SetFloat("_UseLuminance", 0f);
                }
            }
        }

        // ---------------------------------------------------------------- basic builders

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
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(left, bottom);
            rect.offsetMax = new Vector2(-right, -top);
        }

        /// <summary>
        /// Anchors to one of nine points. x and y are insets from the anchored edges (towards the
        /// centre); on a centred axis they are plain offsets (x right, y up).
        /// </summary>
        public static RectTransform At(RectTransform rect, TextAnchor anchor, float x, float y, float w, float h)
        {
            bool left = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.MiddleLeft || anchor == TextAnchor.LowerLeft;
            bool right = anchor == TextAnchor.UpperRight || anchor == TextAnchor.MiddleRight || anchor == TextAnchor.LowerRight;
            bool upper = anchor == TextAnchor.UpperLeft || anchor == TextAnchor.UpperCenter || anchor == TextAnchor.UpperRight;
            bool lower = anchor == TextAnchor.LowerLeft || anchor == TextAnchor.LowerCenter || anchor == TextAnchor.LowerRight;
            Vector2 a = new Vector2(left ? 0f : right ? 1f : 0.5f, upper ? 1f : lower ? 0f : 0.5f);
            rect.anchorMin = a;
            rect.anchorMax = a;
            rect.pivot = a;
            rect.anchoredPosition = new Vector2(right ? -x : x, upper ? -y : y);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }

        public static RectTransform At(Component component, TextAnchor anchor, float x, float y, float w, float h)
        {
            return At((RectTransform)component.transform, anchor, x, y, w, h);
        }

        public static Color Deep(Color c, float amount = 0.45f)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            Color deep = Color.HSVToRGB(Mathf.Repeat(h - 0.012f, 1f), Mathf.Clamp01(s * 1.05f), v * (1f - amount));
            deep.a = c.a;
            return deep;
        }

        public static Color Lift(Color c, float amount = 0.3f)
        {
            Color lifted = Color.Lerp(c, Color.white, amount);
            lifted.a = c.a;
            return lifted;
        }

        public static Color WithAlpha(Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }

        public static Color Scrim(float alpha)
        {
            Color c = Night;
            c.a = alpha;
            return c;
        }

        public static void AddOutline(Graphic graphic, Color color, Vector2 distance)
        {
            Outline outline = graphic.gameObject.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = distance;
            outline.useGraphicAlpha = true;
        }

        public static void AddShadow(Graphic graphic, Color color, Vector2 distance)
        {
            Shadow shadow = graphic.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = distance;
            shadow.useGraphicAlpha = true;
        }

        // ---------------------------------------------------------------- text

        public static UIStroke AddStroke(Graphic graphic, Color stroke, float size, Color shadow, Vector2 shadowOffset, int samples = 10)
        {
            UIStroke effect = graphic.gameObject.AddComponent<UIStroke>();
            effect.StrokeColor = stroke;
            effect.Size = size;
            effect.Samples = samples;
            effect.ShadowColor = shadow;
            effect.ShadowOffset = shadowOffset;
            return effect;
        }

        /// <summary>Chunky display type: Lilita One with a thick outline and a soft drop shadow.</summary>
        public static Text Heading(string name, Transform parent, string text, int size, Color fill, Color stroke,
            TextAnchor anchor = TextAnchor.MiddleCenter, float strokeSize = -1f, bool shadow = true)
        {
            Text label = NewText(name, parent, text, size, fill, Display, anchor);
            float s = strokeSize >= 0f ? strokeSize : Mathf.Clamp(size * 0.085f, 2f, 9f);
            Color shade = new Color(stroke.r * 0.35f, stroke.g * 0.35f, stroke.b * 0.35f, 0.42f);
            if (stroke.a < 0.01f) s = 0f;
            AddStroke(label, stroke, s, shadow ? shade : Color.clear, new Vector2(0f, -Mathf.Max(2f, s * 0.9f)), s > 5f ? 12 : 8);
            return label;
        }

        public static Text Caption(string name, Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            return NewText(name, parent, text, size, color, BodyBold, anchor);
        }

        public static Text Copy(string name, Transform parent, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool wrap = false)
        {
            Text label = NewText(name, parent, text, size, color, Body, anchor);
            if (wrap) label.horizontalOverflow = HorizontalWrapMode.Wrap;
            return label;
        }

        // ---------------------------------------------------------------- surfaces

        public static Image NewSoftShadow(string name, Transform parent, float radius, float spread, float alpha, Vector2 offset)
        {
            Image shadow = NewImage(name, parent, UISprites.RoundedShadow(radius, spread), new Color(0.06f, 0.02f, 0.22f, alpha));
            shadow.type = Image.Type.Sliced;
            shadow.rectTransform.anchorMin = Vector2.zero;
            shadow.rectTransform.anchorMax = Vector2.one;
            shadow.rectTransform.offsetMin = new Vector2(-spread, -spread) + offset;
            shadow.rectTransform.offsetMax = new Vector2(spread, spread) + offset;
            return shadow;
        }

        public static Image NewRounded(string name, Transform parent, float radius, Color color)
        {
            Image image = NewImage(name, parent, UISprites.Rounded(radius), color);
            image.type = Image.Type.Sliced;
            return image;
        }

        public static Image NewRoundedGradient(string name, Transform parent, float radius, Color top, Color bottom)
        {
            Image image = NewRounded(name, parent, radius, Color.white);
            image.gameObject.AddComponent<UIGradient>().Set(top, bottom);
            return image;
        }

        /// <summary>A lavender card with a plum border, a lit rim and a soft shadow. Children go on the returned rect.</summary>
        public static RectTransform NewCard(string name, Transform parent, Vector2 size, float radius = 44f, bool raycast = true, bool shadow = true)
        {
            RectTransform root = NewRect(name, parent);
            root.sizeDelta = size;
            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = raycast;
            hit.canvasRenderer.cullTransparentMesh = false;
            if (shadow) NewSoftShadow("shadow", root, radius, 26f, 0.4f, new Vector2(0f, -16f));
            Image border = NewRounded("border", root, radius, Plum);
            Stretch(border.rectTransform);
            const float edge = 6f;
            Image fill = NewRoundedGradient("fill", root, radius - edge, Color.white, MathX.Hex("#E9E0FF"));
            Stretch(fill.rectTransform, edge, edge, edge, edge);
            Image rim = NewImage("rim", root, UISprites.RoundedOutline(radius - edge, 3f), new Color(1f, 1f, 1f, 0.85f));
            rim.type = Image.Type.Sliced;
            Stretch(rim.rectTransform, edge + 1f, edge + 1f, edge + 1f, edge + 1f);
            return root;
        }

        /// <summary>A translucent dark pill for HUD readouts floating over the 3D scene.</summary>
        public static RectTransform NewGlass(string name, Transform parent, Vector2 size, float radius = 36f, float alpha = 0.82f)
        {
            RectTransform root = NewRect(name, parent);
            root.sizeDelta = size;
            NewSoftShadow("shadow", root, radius, 14f, 0.32f, new Vector2(0f, -8f));
            Image body = NewRoundedGradient("body", root, radius, WithAlpha(MathX.Hex("#4A2CB0"), alpha), WithAlpha(MathX.Hex("#26146B"), alpha));
            Stretch(body.rectTransform);
            Image rim = NewImage("rim", root, UISprites.RoundedOutline(radius, 3f), new Color(1f, 1f, 1f, 0.28f));
            rim.type = Image.Type.Sliced;
            Stretch(rim.rectTransform);
            return root;
        }

        // ---------------------------------------------------------------- buttons

        public static Button NewCandyButton(string name, Transform parent, string label, int fontSize, Vector2 size, CandyStyle style,
            UIIcon? icon = null, float lip = -1f, bool shine = false, bool burst = false)
        {
            float radius = Mathf.Min(size.y * 0.5f, 62f);
            if (lip < 0f) lip = Mathf.Clamp(size.y * 0.1f, 6f, 13f);
            float outline = Mathf.Clamp(size.y * 0.045f, 3f, 6f);

            RectTransform root = NewRect(name, parent);
            root.sizeDelta = size;
            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            hit.canvasRenderer.cullTransparentMesh = false;
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;

            CandyButton candy = root.gameObject.AddComponent<CandyButton>();

            Image shadow = NewSoftShadow("shadow", root, radius, 18f, 0.34f, new Vector2(0f, -lip - 7f));
            candy.Shadow = shadow;

            Image deep = NewRounded("lip", root, radius + outline, style.Deep);
            deep.rectTransform.anchorMin = Vector2.zero;
            deep.rectTransform.anchorMax = Vector2.one;
            deep.rectTransform.offsetMin = new Vector2(-outline, -outline - lip);
            deep.rectTransform.offsetMax = new Vector2(outline, outline);
            candy.Outline = deep;

            RectTransform face = NewRect("face", root);
            Stretch(face);
            candy.Face = face;

            Image body = NewRounded("body", face, radius, Color.white);
            Stretch(body.rectTransform);
            UIGradient gradient = body.gameObject.AddComponent<UIGradient>();
            gradient.Set(style.Top, style.Bottom);
            candy.Body = gradient;

            Image rim = NewImage("rim", face, UISprites.RoundedOutline(radius, 3f), new Color(1f, 1f, 1f, 0.34f));
            rim.type = Image.Type.Sliced;
            Stretch(rim.rectTransform);

            Image gloss = NewRounded("gloss", face, Mathf.Max(8f, radius - 8f), Color.white);
            gloss.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            gloss.rectTransform.anchorMax = new Vector2(1f, 1f);
            gloss.rectTransform.offsetMin = new Vector2(Mathf.Max(10f, radius * 0.42f), 0f);
            gloss.rectTransform.offsetMax = new Vector2(-Mathf.Max(10f, radius * 0.42f), -Mathf.Max(6f, size.y * 0.06f));
            gloss.gameObject.AddComponent<UIGradient>().Set(new Color(1f, 1f, 1f, 0.62f), new Color(1f, 1f, 1f, 0.02f));
            candy.Gloss = gloss;

            if (shine)
            {
                Image mask = NewRounded("shine mask", face, radius, Color.white);
                Stretch(mask.rectTransform);
                Mask clip = mask.gameObject.AddComponent<Mask>();
                clip.showMaskGraphic = false;
                Image band = NewImage("band", mask.transform, UISprites.Band(), new Color(1f, 1f, 1f, 0.55f));
                band.rectTransform.anchorMin = new Vector2(0.5f, 0f);
                band.rectTransform.anchorMax = new Vector2(0.5f, 1f);
                band.rectTransform.sizeDelta = new Vector2(Mathf.Max(70f, size.y * 0.8f), 40f);
                band.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -18f);
                UIShine sweep = mask.gameObject.AddComponent<UIShine>();
                sweep.Band = band.rectTransform;
                sweep.Width = size.x;
            }

            if (!string.IsNullOrEmpty(label) || icon.HasValue)
            {
                Text text = null;
                if (!string.IsNullOrEmpty(label))
                {
                    text = Heading("label", face, label, fontSize, style.Text, style.Stroke);
                    Stretch(text.rectTransform, 8f, 8f, 0f, lip * 0.35f);
                    candy.Label = text;
                    candy.LabelStroke = text.GetComponent<UIStroke>();
                }
                if (icon.HasValue)
                {
                    float isz = Mathf.Min(size.y * 0.58f, 76f);
                    Image iconImage = NewImage("icon", face, UISprites.Icon(icon.Value), style.Text);
                    candy.Icon = iconImage;
                    if (text == null)
                    {
                        At(iconImage.rectTransform, TextAnchor.MiddleCenter, 0f, lip * 0.2f, isz, isz);
                    }
                    else
                    {
                        float tw = text.preferredWidth;
                        float gap = 12f;
                        float total = isz + gap + tw;
                        At(iconImage.rectTransform, TextAnchor.MiddleCenter, -total * 0.5f + isz * 0.5f, lip * 0.2f, isz, isz);
                        At(text.rectTransform, TextAnchor.MiddleCenter, -total * 0.5f + isz + gap + tw * 0.5f, lip * 0.2f, tw + 8f, size.y);
                    }
                }
            }

            UIButtonFeel feel = root.gameObject.AddComponent<UIButtonFeel>();
            feel.Configure(root, face, lip * 0.8f);
            feel.Burst = burst;
            feel.BurstColor = Color.Lerp(style.Top, Color.white, 0.4f);
            candy.Style = style;
            return button;
        }

        public static Button NewRoundButton(string name, Transform parent, UIIcon icon, float diameter, CandyStyle style, string caption = null, bool burst = false)
        {
            Button button = NewCandyButton(name, parent, null, 0, new Vector2(diameter, diameter), style, icon, -1f, false, burst);
            if (!string.IsNullOrEmpty(caption))
            {
                CandyButton candy = button.GetComponent<CandyButton>();
                Text text = Heading("caption", button.transform, caption, Mathf.RoundToInt(Mathf.Max(28f, diameter * 0.24f)), Color.white, MathX.Hex("#1A0D55"));
                At(text.rectTransform, TextAnchor.LowerCenter, 0f, -diameter * 0.36f, diameter + 60f, diameter * 0.32f);
                candy.Label = text;
                candy.LabelStroke = text.GetComponent<UIStroke>();
            }
            return button;
        }

        /// <summary>A candy plate with no interaction: ribbons, badges and headers.</summary>
        public static RectTransform NewPlate(string name, Transform parent, string label, int fontSize, Vector2 size, CandyStyle style, UIIcon? icon = null)
        {
            Button button = NewCandyButton(name, parent, label, fontSize, size, style, icon);
            RectTransform rect = (RectTransform)button.transform;
            Object.Destroy(button.GetComponent<UIButtonFeel>());
            button.GetComponent<Image>().raycastTarget = false;
            Object.Destroy(button);
            return rect;
        }

        public static void SetEnabled(Button button, bool enabled)
        {
            if (button == null) return;
            button.interactable = enabled;
            CanvasGroup group = button.GetComponent<CanvasGroup>();
            if (group == null) group = button.gameObject.AddComponent<CanvasGroup>();
            group.alpha = enabled ? 1f : 0.5f;
        }

        // ---------------------------------------------------------------- slider

        public static Slider NewSlider(string name, Transform parent, Vector2 size, CandyStyle fill)
        {
            float trackHeight = Mathf.Clamp(size.y * 0.36f, 16f, 30f);
            float knob = Mathf.Clamp(size.y, 46f, 68f);

            RectTransform rect = NewRect(name, parent);
            rect.sizeDelta = size;
            Image hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            hit.canvasRenderer.cullTransparentMesh = false;

            Image track = NewRoundedGradient("track", rect, trackHeight * 0.5f, MathX.Hex("#C9BBF5"), MathX.Hex("#E8E0FF"));
            track.raycastTarget = false;
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            track.rectTransform.anchoredPosition = Vector2.zero;
            track.rectTransform.sizeDelta = new Vector2(0f, trackHeight);

            RectTransform fillArea = NewRect("fill area", rect);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.pivot = new Vector2(0.5f, 0.5f);
            fillArea.anchoredPosition = Vector2.zero;
            fillArea.sizeDelta = new Vector2(-knob, trackHeight);
            Image fillImage = NewRounded("fill", fillArea, trackHeight * 0.5f, Color.white);
            fillImage.gameObject.AddComponent<UIGradient>().Set(fill.Top, fill.Bottom);
            fillImage.rectTransform.anchorMin = new Vector2(0f, 0f);
            fillImage.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            fillImage.rectTransform.offsetMin = new Vector2(-knob * 0.5f, 0f);
            fillImage.rectTransform.offsetMax = new Vector2(0f, 0f);

            RectTransform handleArea = NewRect("handle area", rect);
            Stretch(handleArea, knob * 0.5f, knob * 0.5f, 0f, 0f);
            RectTransform handle = NewRect("handle", handleArea);
            handle.sizeDelta = new Vector2(knob, knob);
            Image handleHit = handle.gameObject.AddComponent<Image>();
            handleHit.color = Color.clear;
            handleHit.raycastTarget = true;
            handleHit.canvasRenderer.cullTransparentMesh = false;

            RectTransform visual = NewRect("visual", handle);
            At(visual, TextAnchor.MiddleCenter, 0f, 0f, knob, knob);
            Image halo = NewImage("halo", visual, UISprites.SoftCircle(), WithAlpha(fill.Bottom, 0f));
            At(halo.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, knob * 1.9f, knob * 1.9f);
            Image shadow = NewImage("shadow", visual, UISprites.SoftCircle(), new Color(0.1f, 0.04f, 0.3f, 0.4f));
            At(shadow.rectTransform, TextAnchor.MiddleCenter, 0f, -knob * 0.12f, knob * 1.25f, knob * 1.25f);
            Image outer = NewImage("outer", visual, UISprites.Circle(), fill.Deep);
            At(outer.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, knob, knob);
            Image inner = NewImage("inner", visual, UISprites.Circle(), Color.white);
            At(inner.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, knob - 12f, knob - 12f);
            inner.gameObject.AddComponent<UIGradient>().Set(Color.white, MathX.Hex("#E4DAFF"));
            Image core = NewImage("core", visual, UISprites.Circle(), fill.Bottom);
            At(core.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, knob * 0.34f, knob * 0.34f);

            Slider slider = rect.gameObject.AddComponent<Slider>();
            slider.fillRect = fillImage.rectTransform;
            slider.handleRect = handle;
            slider.targetGraphic = handleHit;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0.5f;
            slider.transition = Selectable.Transition.None;

            SliderKnobFeel feel = rect.gameObject.AddComponent<SliderKnobFeel>();
            feel.Configure(visual, halo, fill.Bottom);
            slider.onValueChanged.AddListener(_ => feel.Pulse());
            return slider;
        }
    }
}
