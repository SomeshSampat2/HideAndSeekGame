using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChromaHide
{
    /// <summary>
    /// Saturation / brightness square with a rainbow hue bar underneath. Both surfaces are rounded
    /// by a stencil mask and carry a lifted thumb that shows the colour being picked.
    /// </summary>
    public class ColorPicker : MonoBehaviour
    {
        public Action<Color> Changed;

        private const int SvResolution = 160;
        private const int HueResolution = 512;

        private float hue;
        private float sat = 0.5f;
        private float val = 0.85f;
        private Texture2D svTexture;
        private Texture2D hueTexture;
        private Color32[] svPixels;
        private RectTransform svRect;
        private RectTransform hueRect;
        private RectTransform svThumb;
        private RectTransform hueThumb;
        private Image svThumbFill;
        private Image hueThumbFill;
        private bool svDown;
        private bool hueDown;
        private float svLift;
        private float hueLift;

        public Color Current
        {
            get { return Color.HSVToRGB(hue, sat, val); }
        }

        public static ColorPicker Create(string name, Transform parent, Vector2 size)
        {
            RectTransform root = UITheme.NewRect(name, parent);
            root.sizeDelta = size;
            ColorPicker picker = root.gameObject.AddComponent<ColorPicker>();
            float barHeight = 64f;
            float gap = 24f;

            picker.svRect = picker.BuildSurface("sv", root, new Vector2(size.x, size.y - barHeight - gap), true, out picker.svThumb, out picker.svThumbFill, out picker.svTexture);
            UITheme.At(picker.svRect, TextAnchor.UpperLeft, 0f, 0f, size.x, size.y - barHeight - gap);
            picker.hueRect = picker.BuildSurface("hue", root, new Vector2(size.x, barHeight), false, out picker.hueThumb, out picker.hueThumbFill, out picker.hueTexture);
            UITheme.At(picker.hueRect, TextAnchor.LowerLeft, 0f, 0f, size.x, barHeight);

            picker.svPixels = new Color32[SvResolution * SvResolution];
            picker.BuildHueTexture();
            picker.Repaint();
            return picker;
        }

        private RectTransform BuildSurface(string name, RectTransform parent, Vector2 size, bool isSv, out RectTransform thumb, out Image thumbFill, out Texture2D texture)
        {
            RectTransform holder = UITheme.NewRect(name, parent);
            holder.sizeDelta = size;
            float radius = isSv ? 34f : size.y * 0.5f;

            UITheme.NewSoftShadow("shadow", holder, radius, 10f, 0.22f, new Vector2(0f, -6f));
            Image edge = UITheme.NewRounded("edge", holder, radius + 4f, Color.white);
            edge.rectTransform.anchorMin = Vector2.zero;
            edge.rectTransform.anchorMax = Vector2.one;
            edge.rectTransform.offsetMin = new Vector2(-4f, -4f);
            edge.rectTransform.offsetMax = new Vector2(4f, 4f);

            Image mask = UITheme.NewRounded("mask", holder, radius, Color.white);
            UITheme.Stretch(mask.rectTransform);
            mask.raycastTarget = true;
            Mask clip = mask.gameObject.AddComponent<Mask>();
            clip.showMaskGraphic = false;

            texture = new Texture2D(isSv ? SvResolution : HueResolution, isSv ? SvResolution : 1, TextureFormat.RGBA32, false)
            {
                name = isSv ? "picker sv" : "picker hue",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            GameObject imageObject = new GameObject("surface", typeof(RectTransform), typeof(RawImage));
            imageObject.transform.SetParent(mask.transform, false);
            RawImage image = imageObject.GetComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = true;
            UITheme.Stretch(image.rectTransform);

            PickerSurface surface = imageObject.AddComponent<PickerSurface>();
            surface.Rect = holder;
            if (isSv)
            {
                surface.OnPick = SetSv;
                surface.OnState = down => svDown = down;
            }
            else
            {
                surface.OnPick = SetHue;
                surface.OnState = down => hueDown = down;
            }

            float d = isSv ? 66f : 76f;
            RectTransform thumbRect = UITheme.NewRect("thumb", holder);
            UITheme.At(thumbRect, TextAnchor.LowerLeft, 0f, 0f, d, d);
            thumbRect.anchorMin = Vector2.zero;
            thumbRect.anchorMax = Vector2.zero;
            thumbRect.pivot = new Vector2(0.5f, 0.5f);
            Image shadow = UITheme.NewImage("shadow", thumbRect, UISprites.SoftCircle(), new Color(0.1f, 0.04f, 0.3f, 0.5f));
            UITheme.At(shadow.rectTransform, TextAnchor.MiddleCenter, 0f, -d * 0.1f, d * 1.35f, d * 1.35f);
            Image ring = UITheme.NewImage("ring", thumbRect, UISprites.Circle(), Color.white);
            UITheme.Stretch(ring.rectTransform);
            Image dark = UITheme.NewImage("dark", thumbRect, UISprites.Circle(), new Color(0.12f, 0.06f, 0.35f, 0.5f));
            UITheme.Stretch(dark.rectTransform, 6f, 6f, 6f, 6f);
            Image fill = UITheme.NewImage("fill", thumbRect, UISprites.Circle(), Color.white);
            UITheme.Stretch(fill.rectTransform, 9f, 9f, 9f, 9f);
            thumb = thumbRect;
            thumbFill = fill;
            return holder;
        }

        private void BuildHueTexture()
        {
            Color32[] pixels = new Color32[hueTexture.width];
            for (int x = 0; x < pixels.Length; x++) pixels[x] = Color.HSVToRGB(x / (float)(pixels.Length - 1) * 0.9995f, 0.92f, 1f);
            hueTexture.SetPixels32(pixels);
            hueTexture.Apply(false);
        }

        private void RebuildSv()
        {
            // HSV to RGB is v * lerp(white, pureHue, s), so the square needs no per-pixel conversion.
            Color pure = Color.HSVToRGB(hue, 1f, 1f);
            float inv = 1f / (SvResolution - 1);
            for (int y = 0; y < SvResolution; y++)
            {
                float v = y * inv;
                for (int x = 0; x < SvResolution; x++)
                {
                    float s = x * inv;
                    float white = 1f - s;
                    svPixels[y * SvResolution + x] = new Color32(
                        (byte)Mathf.RoundToInt(v * (white + s * pure.r) * 255f),
                        (byte)Mathf.RoundToInt(v * (white + s * pure.g) * 255f),
                        (byte)Mathf.RoundToInt(v * (white + s * pure.b) * 255f),
                        255);
                }
            }
            svTexture.SetPixels32(svPixels);
            svTexture.Apply(false);
        }

        public void SetColor(Color color)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            if (s > 0.02f && v > 0.02f) hue = h;
            sat = s;
            val = v;
            Repaint();
        }

        private void Repaint()
        {
            if (svTexture == null || hueTexture == null) return;
            RebuildSv();
            Color c = Current;
            svThumbFill.color = c;
            hueThumbFill.color = Color.HSVToRGB(hue, 1f, 1f);
            PositionThumbs();
        }

        private void PositionThumbs()
        {
            Rect sv = svRect.rect;
            svThumb.anchoredPosition = new Vector2(sat * sv.width, val * sv.height + svLift);
            Rect hr = hueRect.rect;
            float pad = hueThumb.rect.width * 0.12f;
            hueThumb.anchoredPosition = new Vector2(Mathf.Lerp(pad, hr.width - pad, hue / 0.9995f), hr.height * 0.5f + hueLift);
        }

        private void SetSv(Vector2 normalized)
        {
            sat = Mathf.Clamp01(normalized.x);
            val = Mathf.Clamp01(normalized.y);
            svThumbFill.color = Current;
            PositionThumbs();
            Changed?.Invoke(Current);
        }

        private void SetHue(Vector2 normalized)
        {
            hue = Mathf.Clamp01(normalized.x) * 0.9995f;
            RebuildSv();
            svThumbFill.color = Current;
            hueThumbFill.color = Color.HSVToRGB(hue, 1f, 1f);
            PositionThumbs();
            Changed?.Invoke(Current);
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float svTarget = svDown ? 1f : 0f;
            float hueTarget = hueDown ? 1f : 0f;
            float k = 1f - Mathf.Exp(-18f * dt);
            float svScale = Mathf.Lerp(svThumb.localScale.x, Mathf.Lerp(1f, 1.28f, svTarget), k);
            float hueScale = Mathf.Lerp(hueThumb.localScale.x, Mathf.Lerp(1f, 1.22f, hueTarget), k);
            svThumb.localScale = Vector3.one * svScale;
            hueThumb.localScale = Vector3.one * hueScale;
        }

        private void OnDestroy()
        {
            if (svTexture != null) Destroy(svTexture);
            if (hueTexture != null) Destroy(hueTexture);
        }

        private class PickerSurface : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
        {
            public RectTransform Rect;
            public Action<Vector2> OnPick;
            public Action<bool> OnState;

            public void OnPointerDown(PointerEventData eventData)
            {
                OnState?.Invoke(true);
                Pick(eventData);
            }

            public void OnDrag(PointerEventData eventData)
            {
                Pick(eventData);
            }

            public void OnPointerUp(PointerEventData eventData)
            {
                OnState?.Invoke(false);
            }

            private void Pick(PointerEventData eventData)
            {
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Rect, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
                Rect r = Rect.rect;
                OnPick?.Invoke(new Vector2((local.x - r.xMin) / r.width, (local.y - r.yMin) / r.height));
            }
        }
    }
}
