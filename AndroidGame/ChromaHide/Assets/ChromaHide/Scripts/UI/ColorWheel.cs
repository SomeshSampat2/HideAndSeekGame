using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChromaHide
{
    public class ColorWheel : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public Action<float, float> OnChanged;

        public float Hue { get; private set; }
        public float Saturation { get; private set; }

        private RawImage wheel;
        private RectTransform marker;
        private RectTransform rect;

        public void Build(Transform parent, Vector2 size)
        {
            rect = GetComponent<RectTransform>();
            if (rect == null) rect = gameObject.AddComponent<RectTransform>();
            rect.sizeDelta = size;

            GameObject wheelGo = new GameObject("wheel", typeof(RectTransform), typeof(RawImage));
            wheelGo.transform.SetParent(transform, false);
            wheel = wheelGo.GetComponent<RawImage>();
            wheel.texture = MakeWheel(256);
            wheel.raycastTarget = true;
            RectTransform wheelRect = wheel.rectTransform;
            UITheme.Stretch(wheelRect);
            ColorWheelDrag drag = wheelGo.AddComponent<ColorWheelDrag>();
            drag.Wheel = this;

            GameObject markerGo = new GameObject("marker", typeof(RectTransform), typeof(Image));
            markerGo.transform.SetParent(transform, false);
            marker = markerGo.GetComponent<RectTransform>();
            marker.sizeDelta = new Vector2(26f, 26f);
            Image image = markerGo.GetComponent<Image>();
            image.sprite = UITheme.CircleSprite;
            image.color = new Color(0f, 0f, 0f, 0f);
            image.raycastTarget = false;
            Image ring = UITheme.NewImage("ring", marker, UITheme.CircleSprite, Color.white);
            UITheme.Stretch(ring.rectTransform, 3f, 3f, 3f, 3f);
            Image inner = UITheme.NewImage("inner", marker, UITheme.CircleSprite, new Color(0f, 0f, 0f, 0.25f));
            UITheme.Stretch(inner.rectTransform, 5f, 5f, 5f, 5f);
        }

        private Texture2D MakeWheel(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "hsv wheel";
            tex.wrapMode = TextureWrapMode.Clamp;
            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 1f)
                {
                    pixels[y * size + x] = new Color32(0, 0, 0, 0);
                    continue;
                }
                float h = Mathf.Repeat(Mathf.Atan2(dy, dx) / MathX.Tau, 1f);
                Color c = Color.HSVToRGB(h, Mathf.Clamp01(d), 1f);
                float edge = Mathf.Clamp01((1f - d) * half * 0.5f);
                pixels[y * size + x] = new Color32(
                    (byte)(c.r * 255f), (byte)(c.g * 255f), (byte)(c.b * 255f), (byte)(edge * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        public void SetColor(Color color)
        {
            Color.RGBToHSV(color, out float h, out float s, out _);
            Hue = h;
            Saturation = s;
            UpdateMarker();
        }

        public void SetHsv(float h, float s)
        {
            Hue = Mathf.Repeat(h, 1f);
            Saturation = Mathf.Clamp01(s);
            UpdateMarker();
            OnChanged?.Invoke(Hue, Saturation);
        }

        private void UpdateMarker()
        {
            if (marker == null || rect == null) return;
            float radius = Mathf.Min(rect.rect.width, rect.rect.height) * 0.5f;
            float angle = Hue * MathX.Tau;
            marker.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Saturation * radius;
        }

        public void OnPointerDown(PointerEventData eventData) => Pick(eventData);
        public void OnDrag(PointerEventData eventData) => Pick(eventData);
        public void OnPointerUp(PointerEventData eventData) { }

        public void Pick(PointerEventData eventData)
        {
            if (rect == null) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out Vector2 local))
                return;
            float radius = Mathf.Min(rect.rect.width, rect.rect.height) * 0.5f;
            float d = local.magnitude / Mathf.Max(1f, radius);
            float h = Mathf.Repeat(Mathf.Atan2(local.y, local.x) / MathX.Tau, 1f);
            SetHsv(h, Mathf.Clamp01(d));
        }
    }

    public class ColorWheelDrag : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public ColorWheel Wheel;

        public void OnPointerDown(PointerEventData eventData) => Wheel.Pick(eventData);
        public void OnDrag(PointerEventData eventData) => Wheel.Pick(eventData);
    }
}
