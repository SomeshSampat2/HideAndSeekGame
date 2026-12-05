using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChromaHide
{
    /// <summary>Handles that let a built candy button be recoloured and relabelled at runtime.</summary>
    public class CandyButton : MonoBehaviour
    {
        public RectTransform Face;
        public UIGradient Body;
        public Image Outline;
        public Image Gloss;
        public Image Shadow;
        public Image Icon;
        public Text Label;
        public UIStroke LabelStroke;
        public CandyStyle Style;
        public float StrokeSize = 4f;

        public void Apply(CandyStyle style)
        {
            Style = style;
            if (Body != null) Body.Set(style.Top, style.Bottom);
            if (Outline != null) Outline.color = style.Deep;
            if (Label != null) Label.color = style.Text;
            if (Icon != null) Icon.color = style.Text;
            if (LabelStroke != null)
            {
                bool on = style.Stroke.a > 0.01f;
                LabelStroke.StrokeColor = style.Stroke;
                LabelStroke.Size = on ? StrokeSize : 0f;
                LabelStroke.ShadowColor = on ? new Color(style.Stroke.r * 0.35f, style.Stroke.g * 0.35f, style.Stroke.b * 0.35f, 0.42f) : Color.clear;
                LabelStroke.Apply();
            }
        }

        public void SetLabel(string text)
        {
            if (Label != null) Label.text = text;
        }
    }

    /// <summary>Knob pop and glow while a slider is dragged or its value changes.</summary>
    public class SliderKnobFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        private RectTransform visual;
        private Image halo;
        private Color accent;
        private bool pressed;
        private float amount;
        private float pulse;

        public void Configure(RectTransform knobVisual, Image haloImage, Color accentColor)
        {
            visual = knobVisual;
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

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            amount = Mathf.MoveTowards(amount, pressed ? 1f : 0f, dt * 9f);
            pulse = Mathf.MoveTowards(pulse, 0f, dt * 4f);
            float k = Mathf.Max(amount, pulse * 0.6f);
            if (visual != null) visual.localScale = Vector3.one * Mathf.Lerp(1f, 1.2f, UIEase.OutCubic(k));
            if (halo != null)
            {
                Color c = accent;
                c.a = Mathf.Lerp(0f, 0.38f, k);
                halo.color = c;
            }
        }

        private void OnDisable()
        {
            pressed = false;
            amount = 0f;
            pulse = 0f;
            if (visual != null) visual.localScale = Vector3.one;
            if (halo != null) halo.color = new Color(accent.r, accent.g, accent.b, 0f);
        }
    }

    /// <summary>A pill with a sliding candy highlight behind the selected option.</summary>
    public class UISegmented : MonoBehaviour
    {
        public Action<int> Changed;

        private RectTransform highlight;
        private Text[] labels;
        private UIStroke[] strokes;
        private float[] strokeSizes;
        private Color[] strokeColors;
        private RectTransform[] cells;
        private int index;
        private float position;
        private float cellWidth;
        private float pad;
        private CandyStyle selectedStyle;
        private UIGradient gradient;
        private Image outline;

        public int Index
        {
            get { return index; }
        }

        public static UISegmented Create(string name, Transform parent, Vector2 size, string[] options, CandyStyle selected, int fontSize = 30)
        {
            RectTransform root = UITheme.NewRect(name, parent);
            root.sizeDelta = size;
            UISegmented seg = root.gameObject.AddComponent<UISegmented>();
            float radius = size.y * 0.5f;
            seg.pad = 7f;
            seg.selectedStyle = selected;
            seg.cellWidth = (size.x - seg.pad * 2f) / options.Length;

            Image track = UITheme.NewRoundedGradient("track", root, radius, MathX.Hex("#CDBFF6"), MathX.Hex("#E6DDFF"));
            UITheme.Stretch(track.rectTransform);
            Image rim = UITheme.NewImage("rim", root, UISprites.RoundedOutline(radius, 3f), new Color(1f, 1f, 1f, 0.7f));
            rim.type = Image.Type.Sliced;
            UITheme.Stretch(rim.rectTransform);

            RectTransform hl = UITheme.NewRect("highlight", root);
            UITheme.At(hl, TextAnchor.MiddleLeft, seg.pad, 0f, seg.cellWidth, size.y - seg.pad * 2f);
            seg.highlight = hl;
            Image lip = UITheme.NewRounded("lip", hl, radius - seg.pad, selected.Deep);
            UITheme.Stretch(lip.rectTransform, 0f, 0f, 3f, -3f);
            seg.outline = lip;
            Image body = UITheme.NewRounded("body", hl, radius - seg.pad, Color.white);
            UITheme.Stretch(body.rectTransform, 0f, 0f, 0f, 3f);
            seg.gradient = body.gameObject.AddComponent<UIGradient>();
            seg.gradient.Set(selected.Top, selected.Bottom);
            Image gloss = UITheme.NewRounded("gloss", hl, Mathf.Max(8f, radius - seg.pad - 6f), Color.white);
            gloss.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            gloss.rectTransform.anchorMax = new Vector2(1f, 1f);
            gloss.rectTransform.offsetMin = new Vector2(14f, 3f);
            gloss.rectTransform.offsetMax = new Vector2(-14f, -6f);
            gloss.gameObject.AddComponent<UIGradient>().Set(new Color(1f, 1f, 1f, 0.55f), new Color(1f, 1f, 1f, 0f));

            seg.cells = new RectTransform[options.Length];
            seg.labels = new Text[options.Length];
            seg.strokes = new UIStroke[options.Length];
            seg.strokeSizes = new float[options.Length];
            seg.strokeColors = new Color[options.Length];
            for (int i = 0; i < options.Length; i++)
            {
                int captured = i;
                RectTransform cell = UITheme.NewRect("cell " + i, root);
                UITheme.At(cell, TextAnchor.MiddleLeft, seg.pad + i * seg.cellWidth, 0f, seg.cellWidth, size.y);
                Image hit = cell.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.raycastTarget = true;
                hit.canvasRenderer.cullTransparentMesh = false;
                Button button = cell.gameObject.AddComponent<Button>();
                button.targetGraphic = hit;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => seg.Set(captured, true));
                Text label = UITheme.Heading("label", cell, options[i], fontSize, Color.white, selected.Stroke);
                UITheme.Stretch(label.rectTransform);
                seg.cells[i] = cell;
                seg.labels[i] = label;
                seg.strokes[i] = label.GetComponent<UIStroke>();
                seg.strokeSizes[i] = seg.strokes[i].Size;
                seg.strokeColors[i] = seg.strokes[i].ShadowColor;
            }
            seg.position = 0f;
            seg.Refresh();
            return seg;
        }

        public void SetStyle(CandyStyle style)
        {
            selectedStyle = style;
            if (gradient != null) gradient.Set(style.Top, style.Bottom);
            if (outline != null) outline.color = style.Deep;
            Refresh();
        }

        public void Set(int i, bool notify = false)
        {
            i = Mathf.Clamp(i, 0, cells.Length - 1);
            bool changed = i != index;
            index = i;
            Refresh();
            if (notify && changed) Changed?.Invoke(i);
        }

        private void Refresh()
        {
            for (int i = 0; i < labels.Length; i++)
            {
                bool on = i == index;
                labels[i].color = on ? selectedStyle.Text : UITheme.InkSoft;
                strokes[i].StrokeColor = selectedStyle.Stroke;
                strokes[i].Size = on ? strokeSizes[i] : 0f;
                strokes[i].ShadowColor = on ? strokeColors[i] : Color.clear;
                strokes[i].Apply();
            }
        }

        private void Update()
        {
            float target = index;
            position = Mathf.Lerp(position, target, 1f - Mathf.Exp(-16f * Mathf.Min(Time.unscaledDeltaTime, 0.05f)));
            if (Mathf.Abs(position - target) < 0.002f) position = target;
            if (highlight != null) highlight.anchoredPosition = new Vector2(pad + position * cellWidth, highlight.anchoredPosition.y);
        }
    }

    /// <summary>iOS-style switch with a candy-coloured on state.</summary>
    public class UIToggle : MonoBehaviour
    {
        public Action<bool> Changed;

        private bool on;
        private float amount;
        private RectTransform knob;
        private UIGradient trackGradient;
        private Image trackLip;
        private Image check;
        private CandyStyle style;
        private float travel;
        private float pad;

        public bool On
        {
            get { return on; }
        }

        public static UIToggle Create(string name, Transform parent, Vector2 size, CandyStyle onStyle)
        {
            RectTransform root = UITheme.NewRect(name, parent);
            root.sizeDelta = size;
            UIToggle toggle = root.gameObject.AddComponent<UIToggle>();
            toggle.style = onStyle;
            toggle.pad = 7f;
            float radius = size.y * 0.5f;
            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.raycastTarget = true;
            hit.canvasRenderer.cullTransparentMesh = false;
            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => toggle.Set(!toggle.on, true));

            Image lip = UITheme.NewRounded("lip", root, radius, MathX.Hex("#A99BDD"));
            UITheme.Stretch(lip.rectTransform, 0f, 0f, 4f, -4f);
            toggle.trackLip = lip;
            Image body = UITheme.NewRounded("track", root, radius, Color.white);
            UITheme.Stretch(body.rectTransform);
            toggle.trackGradient = body.gameObject.AddComponent<UIGradient>();

            float k = size.y - toggle.pad * 2f;
            RectTransform knobRect = UITheme.NewRect("knob", root);
            UITheme.At(knobRect, TextAnchor.MiddleLeft, toggle.pad, 2f, k, k);
            UITheme.NewSoftShadow("shadow", knobRect, k * 0.5f, 6f, 0.35f, new Vector2(0f, -4f));
            Image face = UITheme.NewImage("face", knobRect, UISprites.Circle(), Color.white);
            UITheme.Stretch(face.rectTransform);
            face.gameObject.AddComponent<UIGradient>().Set(Color.white, MathX.Hex("#E7DEFF"));
            Image tick = UITheme.NewImage("check", knobRect, UISprites.Icon(UIIcon.Check), onStyle.Bottom);
            UITheme.At(tick.rectTransform, TextAnchor.MiddleCenter, 0f, 0f, k * 0.56f, k * 0.56f);
            toggle.check = tick;
            toggle.knob = knobRect;
            toggle.travel = size.x - toggle.pad * 2f - k;
            toggle.Paint();
            return toggle;
        }

        public void Set(bool value, bool notify = false)
        {
            bool changed = value != on;
            on = value;
            if (notify && changed) Changed?.Invoke(value);
            if (!isActiveAndEnabled)
            {
                amount = on ? 1f : 0f;
                Paint();
            }
        }

        private void OnEnable()
        {
            amount = on ? 1f : 0f;
            Paint();
        }

        private void Paint()
        {
            if (knob == null) return;
            float e = UIEase.OutCubic(amount);
            Color top = Color.Lerp(MathX.Hex("#D3C7F5"), style.Top, e);
            Color bottom = Color.Lerp(MathX.Hex("#B9ABEA"), style.Bottom, e);
            trackGradient.Set(top, bottom);
            trackLip.color = Color.Lerp(MathX.Hex("#9C8DD6"), style.Deep, e);
            knob.anchoredPosition = new Vector2(pad + travel * e, knob.anchoredPosition.y);
            Color c = style.Bottom;
            c.a = Mathf.Clamp01((amount - 0.3f) / 0.7f);
            check.color = c;
        }

        private void Update()
        {
            float target = on ? 1f : 0f;
            if (Mathf.Approximately(amount, target)) return;
            amount = Mathf.MoveTowards(amount, target, Time.unscaledDeltaTime * 7f);
            Paint();
        }
    }

    /// <summary>A glossy capsule progress bar that eases towards its value.</summary>
    public class UIBar : MonoBehaviour
    {
        private RectTransform fill;
        private UIGradient gradient;
        private Image lip;
        private float shown;
        private float target;
        private bool fillShown = true;

        public static UIBar Create(string name, Transform parent, Vector2 size, CandyStyle style, Color trackColor)
        {
            RectTransform root = UITheme.NewRect(name, parent);
            root.sizeDelta = size;
            UIBar bar = root.gameObject.AddComponent<UIBar>();
            float radius = size.y * 0.5f;
            Image track = UITheme.NewRounded("track", root, radius, trackColor);
            UITheme.Stretch(track.rectTransform);
            Image fillImage = UITheme.NewRounded("fill", root, radius, Color.white);
            bar.fill = fillImage.rectTransform;
            bar.fill.anchorMin = Vector2.zero;
            bar.fill.anchorMax = new Vector2(0f, 1f);
            bar.fill.offsetMin = new Vector2(3f, 3f);
            bar.fill.offsetMax = new Vector2(-3f, -3f);
            bar.gradient = fillImage.gameObject.AddComponent<UIGradient>();
            bar.gradient.Set(style.Top, style.Bottom);
            Image gloss = UITheme.NewRounded("gloss", bar.fill, Mathf.Max(4f, radius - 3f), Color.white);
            gloss.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            gloss.rectTransform.anchorMax = new Vector2(1f, 1f);
            gloss.rectTransform.offsetMin = new Vector2(6f, 0f);
            gloss.rectTransform.offsetMax = new Vector2(-6f, -2f);
            gloss.gameObject.AddComponent<UIGradient>().Set(new Color(1f, 1f, 1f, 0.6f), new Color(1f, 1f, 1f, 0f));
            Image rim = UITheme.NewImage("rim", root, UISprites.RoundedOutline(radius, 2.5f), new Color(1f, 1f, 1f, 0.3f));
            rim.type = Image.Type.Sliced;
            UITheme.Stretch(rim.rectTransform);
            return bar;
        }

        public void SetStyle(CandyStyle style)
        {
            gradient.Set(style.Top, style.Bottom);
        }

        public void SetColor(Color top, Color bottom)
        {
            gradient.Set(top, bottom);
        }

        public void Set(float value, bool instant = false)
        {
            target = Mathf.Clamp01(value);
            if (instant) shown = target;
            Apply();
        }

        private void Apply()
        {
            fill.anchorMax = new Vector2(shown, 1f);
            bool show = shown > 0.004f;
            if (show != fillShown)
            {
                fillShown = show;
                fill.gameObject.SetActive(show);
            }
        }

        private void Update()
        {
            if (Mathf.Approximately(shown, target)) return;
            shown = Mathf.Lerp(shown, target, 1f - Mathf.Exp(-12f * Mathf.Min(Time.unscaledDeltaTime, 0.05f)));
            if (Mathf.Abs(shown - target) < 0.002f) shown = target;
            Apply();
        }
    }
}
