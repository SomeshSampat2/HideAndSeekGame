using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChromaHide
{
    public static class UIEase
    {
        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return 1f - Mathf.Pow(1f - t, 3f);
        }

        public static float OutBack(float t, float overshoot = 1.70158f)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
        }

        public static float OutElastic(float t)
        {
            t = Mathf.Clamp01(t);
            if (t <= 0f || t >= 1f) return t;
            return Mathf.Pow(2f, -9f * t) * Mathf.Sin((t * 10f - 0.75f) * (MathX.Tau / 3f)) + 1f;
        }
    }

    /// <summary>Thick text outline, drop shadow and optional vertical gradient fill in one mesh pass.</summary>
    public class UIStroke : BaseMeshEffect
    {
        public Color StrokeColor = new Color(0.16f, 0.09f, 0.4f, 1f);
        public float Size = 4f;
        public int Samples = 8;
        public Color ShadowColor = new Color(0f, 0f, 0f, 0f);
        public Vector2 ShadowOffset = new Vector2(0f, -4f);
        public bool Gradient;
        public Color Top = Color.white;
        public Color Bottom = Color.white;

        private static readonly List<UIVertex> source = new List<UIVertex>(512);
        private static readonly List<UIVertex> output = new List<UIVertex>(4096);

        public void Apply()
        {
            if (graphic != null) graphic.SetVerticesDirty();
        }

        private static void Emit(Vector2 offset, Color32 color)
        {
            for (int i = 0; i < source.Count; i++)
            {
                UIVertex v = source[i];
                v.position += new Vector3(offset.x, offset.y, 0f);
                v.color = new Color32(color.r, color.g, color.b, (byte)(color.a * v.color.a / 255));
                output.Add(v);
            }
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            source.Clear();
            vh.GetUIVertexStream(source);
            if (source.Count == 0) return;
            output.Clear();

            int samples = Mathf.Clamp(Samples, 4, 16);
            if (ShadowColor.a > 0.001f)
            {
                Color32 shadow = ShadowColor;
                Emit(ShadowOffset, shadow);
                if (Size > 0.01f)
                    for (int s = 0; s < samples; s++)
                    {
                        float a = s * MathX.Tau / samples;
                        Emit(ShadowOffset + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Size, shadow);
                    }
            }
            if (Size > 0.01f)
            {
                Color32 stroke = StrokeColor;
                for (int s = 0; s < samples; s++)
                {
                    float a = s * MathX.Tau / samples;
                    Emit(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Size, stroke);
                }
            }

            float minY = float.MaxValue;
            float maxY = float.MinValue;
            if (Gradient)
            {
                for (int i = 0; i < source.Count; i++)
                {
                    float y = source[i].position.y;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }
            for (int i = 0; i < source.Count; i++)
            {
                UIVertex v = source[i];
                if (Gradient)
                {
                    float t = Mathf.InverseLerp(minY, maxY, v.position.y);
                    Color c = Color.Lerp(Bottom, Top, t);
                    v.color = new Color32((byte)(c.r * v.color.r), (byte)(c.g * v.color.g), (byte)(c.b * v.color.b), (byte)(c.a * v.color.a));
                }
                output.Add(v);
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(output);
        }
    }

    /// <summary>Vertical colour ramp across the graphic's rect; multiplies the Image tint.</summary>
    public class UIGradient : BaseMeshEffect
    {
        public Color Top = Color.white;
        public Color Bottom = Color.white;

        public void Set(Color top, Color bottom)
        {
            Top = top;
            Bottom = bottom;
            if (graphic != null) graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            int count = vh.currentVertCount;
            if (!IsActive() || count == 0) return;
            Rect rect = graphic.rectTransform.rect;
            UIVertex v = default;
            for (int i = 0; i < count; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                float t = Mathf.InverseLerp(rect.yMin, rect.yMax, v.position.y);
                Color c = Color.Lerp(Bottom, Top, t);
                v.color = new Color32((byte)(c.r * v.color.r), (byte)(c.g * v.color.g), (byte)(c.b * v.color.b), (byte)(c.a * v.color.a));
                vh.SetUIVertex(v, i);
            }
        }
    }

    /// <summary>Springy entrance: scale overshoot, slide and fade, replayed every time the object is enabled.</summary>
    public class UIPop : MonoBehaviour
    {
        public float Delay;
        public float Duration = 0.5f;
        public float FromScale = 0.72f;
        public Vector2 SlideFrom;
        public bool Fade = true;
        public float Overshoot = 1.6f;

        private RectTransform rect;
        private CanvasGroup group;
        private Vector2 rest;
        private bool captured;
        private float clock;
        private bool running;

        public void Rebase()
        {
            rect = (RectTransform)transform;
            rest = rect.anchoredPosition;
            captured = true;
        }

        private void OnEnable()
        {
            if (rect == null) rect = (RectTransform)transform;
            if (!captured) Rebase();
            if (group == null && Fade)
            {
                group = GetComponent<CanvasGroup>();
                if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            }
            clock = -Delay;
            running = true;
            Apply(0f);
        }

        private void Apply(float t)
        {
            rect.localScale = Vector3.one * Mathf.LerpUnclamped(FromScale, 1f, UIEase.OutBack(t, Overshoot));
            rect.anchoredPosition = rest + SlideFrom * (1f - UIEase.OutCubic(t));
            if (group != null) group.alpha = Mathf.Clamp01(t * 2.4f);
        }

        private void Update()
        {
            if (!running) return;
            clock += Time.unscaledDeltaTime;
            float t = Duration <= 0f ? 1f : Mathf.Clamp01(clock / Duration);
            Apply(t);
            if (t >= 1f)
            {
                running = false;
                rect.localScale = Vector3.one;
                rect.anchoredPosition = rest;
                if (group != null) group.alpha = 1f;
            }
        }

        private void OnDisable()
        {
            if (rect == null) return;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = rest;
            if (group != null) group.alpha = 1f;
        }
    }

    /// <summary>Gentle looping motion for logos, hero art, decorations and call-to-action buttons.</summary>
    public class UIIdle : MonoBehaviour
    {
        public Vector2 Move;
        public float Rotate;
        public float ScaleAmount;
        public float Speed = 1f;
        public float Phase;

        private RectTransform rect;
        private Vector2 rest;
        private float restRotation;
        private Vector3 restScale = Vector3.one;
        private bool captured;

        public void Rebase()
        {
            rect = (RectTransform)transform;
            rest = rect.anchoredPosition;
            restRotation = rect.localEulerAngles.z;
            restScale = rect.localScale;
            captured = true;
        }

        private void OnEnable()
        {
            if (rect == null) rect = (RectTransform)transform;
            if (!captured) Rebase();
        }

        private void Update()
        {
            float t = Time.unscaledTime * Speed * MathX.Tau + Phase;
            rect.anchoredPosition = rest + new Vector2(Mathf.Sin(t * 0.73f + 1.3f) * Move.x, Mathf.Sin(t) * Move.y);
            rect.localRotation = Quaternion.Euler(0f, 0f, restRotation + Mathf.Sin(t * 0.81f + 0.6f) * Rotate);
            rect.localScale = restScale * (1f + Mathf.Sin(t * 1.17f) * ScaleAmount);
        }

        private void OnDisable()
        {
            if (rect == null || !captured) return;
            rect.anchoredPosition = rest;
            rect.localRotation = Quaternion.Euler(0f, 0f, restRotation);
            rect.localScale = restScale;
        }
    }

    /// <summary>Continuous rotation for sunbursts and loaders.</summary>
    public class UISpin : MonoBehaviour
    {
        public float DegreesPerSecond = 20f;

        private void Update()
        {
            transform.Rotate(0f, 0f, DegreesPerSecond * Time.unscaledDeltaTime);
        }
    }

    /// <summary>A glossy band that sweeps across a button every few seconds.</summary>
    public class UIShine : MonoBehaviour
    {
        public RectTransform Band;
        public float Period = 3.4f;
        public float Sweep = 0.55f;
        public float Width = 480f;
        public float Offset;

        private void Update()
        {
            if (Band == null) return;
            float t = Mathf.Repeat(Time.unscaledTime + Offset, Period) / Sweep;
            if (t > 1f)
            {
                Band.gameObject.SetActive(false);
                return;
            }
            Band.gameObject.SetActive(true);
            float eased = Mathf.SmoothStep(0f, 1f, t);
            Band.anchoredPosition = new Vector2(Mathf.Lerp(-Width * 0.7f, Width * 0.7f, eased), 0f);
        }
    }

    /// <summary>Squishy press feedback: the face sinks into its lip, the whole button springs back.</summary>
    public class UIButtonFeel : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public RectTransform Root;
        public RectTransform Face;
        public float Depth = 8f;
        public bool Burst;
        public Color BurstColor = Color.white;
        public Action<bool> OnPress;

        private Button button;
        private Vector2 faceRest;
        private float scale = 1f;
        private float velocity;
        private float press;
        private bool down;
        private bool hover;
        private bool captured;

        public void Configure(RectTransform root, RectTransform face, float depth)
        {
            Root = root;
            Face = face;
            Depth = depth;
            faceRest = face != null ? face.anchoredPosition : Vector2.zero;
            captured = true;
            button = GetComponent<Button>();
        }

        private bool Active => button == null || (button.interactable && button.IsActive());

        public void OnPointerEnter(PointerEventData eventData)
        {
            hover = true;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hover = false;
            if (down)
            {
                down = false;
                OnPress?.Invoke(false);
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!Active) return;
            down = true;
            velocity -= 1.4f;
            OnPress?.Invoke(true);
            if (Burst) UIFx.BurstAtScreen(eventData.position, BurstColor, 7);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!down) return;
            down = false;
            OnPress?.Invoke(false);
        }

        private void Update()
        {
            if (Root == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            float target = down ? 0.95f : (hover && !Input.touchSupported ? 1.035f : 1f);
            velocity += ((target - scale) * 640f - velocity * 21f) * dt;
            scale += velocity * dt;
            Root.localScale = new Vector3(scale, scale, 1f);
            press = Mathf.MoveTowards(press, down ? 1f : 0f, dt * 16f);
            if (Face != null && captured) Face.anchoredPosition = faceRest + Vector2.down * (Depth * press);
        }

        private void OnDisable()
        {
            down = false;
            hover = false;
            scale = 1f;
            velocity = 0f;
            press = 0f;
            if (Root != null) Root.localScale = Vector3.one;
            if (Face != null && captured) Face.anchoredPosition = faceRest;
        }
    }

    /// <summary>Pooled sparkle and confetti particles drawn above every screen.</summary>
    public class UIFx : MonoBehaviour
    {
        public static UIFx Instance;

        private struct Particle
        {
            public RectTransform Rect;
            public Image Image;
            public Vector2 Position;
            public Vector2 Velocity;
            public float Rotation;
            public float Spin;
            public float Life;
            public float MaxLife;
            public float Size;
            public float Gravity;
            public float Drag;
            public bool Active;
        }

        private Particle[] pool;
        private RectTransform layer;
        private Sprite[] sprites;
        private int cursor;
        private readonly List<int> live = new List<int>();

        public static void Create(RectTransform fxLayer, int capacity = 200)
        {
            UIFx fx = fxLayer.gameObject.AddComponent<UIFx>();
            fx.layer = fxLayer;
            fx.sprites = new[] { UISprites.Star(), UISprites.Sparkle(), UISprites.Circle(), UISprites.Rounded(6f) };
            fx.pool = new Particle[capacity];
            for (int i = 0; i < capacity; i++)
            {
                Image image = UITheme.NewImage("fx", fxLayer, fx.sprites[0], Color.white);
                image.raycastTarget = false;
                image.gameObject.SetActive(false);
                fx.pool[i].Rect = image.rectTransform;
                fx.pool[i].Image = image;
            }
            Instance = fx;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void BurstAtScreen(Vector2 screen, Color tint, int count = 8)
        {
            if (Instance == null) return;
            Instance.Burst(Instance.ToLocal(screen), count, new[] { tint, Color.white, Color.Lerp(tint, Color.white, 0.5f) }, 340f, 22f, 700f, 0.62f);
        }

        public static void BurstAtRect(RectTransform target, Color[] palette, int count = 14, float speed = 420f, float size = 28f)
        {
            if (Instance == null || target == null) return;
            Vector3 world = target.TransformPoint(target.rect.center);
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(null, world);
            Instance.Burst(Instance.ToLocal(screen), count, palette, speed, size, 760f, 0.8f);
        }

        public static void ConfettiRain(Color[] palette, int count = 70)
        {
            if (Instance == null) return;
            Instance.Rain(palette, count);
        }

        private Vector2 ToLocal(Vector2 screen)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out Vector2 local);
            return local;
        }

        private int Take()
        {
            for (int n = 0; n < pool.Length; n++)
            {
                int i = (cursor + n) % pool.Length;
                if (!pool[i].Active)
                {
                    cursor = (i + 1) % pool.Length;
                    return i;
                }
            }
            int stolen = cursor;
            cursor = (cursor + 1) % pool.Length;
            return stolen;
        }

        public void Burst(Vector2 local, int count, Color[] palette, float speed, float size, float gravity, float life)
        {
            for (int n = 0; n < count; n++)
            {
                int i = Take();
                float angle = UnityEngine.Random.value * MathX.Tau;
                float v = speed * UnityEngine.Random.Range(0.45f, 1f);
                Color c = palette[UnityEngine.Random.Range(0, palette.Length)];
                Spawn(i, local, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.85f + 0.25f) * v, size * UnityEngine.Random.Range(0.55f, 1.15f),
                    life * UnityEngine.Random.Range(0.7f, 1.15f), gravity, 2.4f, c, UnityEngine.Random.Range(0, 2));
            }
        }

        private void Rain(Color[] palette, int count)
        {
            Rect r = layer.rect;
            for (int n = 0; n < count; n++)
            {
                int i = Take();
                Vector2 pos = new Vector2(UnityEngine.Random.Range(r.xMin, r.xMax), r.yMax + UnityEngine.Random.Range(20f, 260f));
                Vector2 vel = new Vector2(UnityEngine.Random.Range(-90f, 90f), UnityEngine.Random.Range(-420f, -160f));
                Spawn(i, pos, vel, UnityEngine.Random.Range(16f, 30f), UnityEngine.Random.Range(2.4f, 3.6f), 160f, 0.35f,
                    palette[UnityEngine.Random.Range(0, palette.Length)], UnityEngine.Random.Range(0, 4));
            }
        }

        private void Spawn(int i, Vector2 pos, Vector2 vel, float size, float life, float gravity, float drag, Color color, int sprite)
        {
            Particle p = pool[i];
            p.Active = true;
            p.Position = pos;
            p.Velocity = vel;
            p.Rotation = UnityEngine.Random.Range(0f, 360f);
            p.Spin = UnityEngine.Random.Range(-420f, 420f);
            p.Life = 0f;
            p.MaxLife = life;
            p.Size = size;
            p.Gravity = gravity;
            p.Drag = drag;
            p.Image.sprite = sprites[Mathf.Clamp(sprite, 0, sprites.Length - 1)];
            p.Image.color = color;
            p.Rect.sizeDelta = new Vector2(size, sprite == 3 ? size * 0.55f : size);
            p.Rect.gameObject.SetActive(true);
            p.Rect.SetAsLastSibling();
            pool[i] = p;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < pool.Length; i++)
            {
                if (!pool[i].Active) continue;
                Particle p = pool[i];
                p.Life += dt;
                if (p.Life >= p.MaxLife)
                {
                    p.Active = false;
                    p.Rect.gameObject.SetActive(false);
                    pool[i] = p;
                    continue;
                }
                p.Velocity.y -= p.Gravity * dt;
                p.Velocity *= Mathf.Exp(-p.Drag * dt * 0.35f);
                p.Position += p.Velocity * dt;
                p.Rotation += p.Spin * dt;
                float t = p.Life / p.MaxLife;
                float pop = Mathf.Clamp01(p.Life / 0.12f);
                float fade = 1f - Mathf.Clamp01((t - 0.65f) / 0.35f);
                p.Rect.anchoredPosition = p.Position;
                p.Rect.localRotation = Quaternion.Euler(0f, 0f, p.Rotation);
                p.Rect.localScale = Vector3.one * (UIEase.OutBack(pop) * (1f - t * 0.25f));
                Color c = p.Image.color;
                c.a = fade;
                p.Image.color = c;
                pool[i] = p;
            }
        }
    }

    /// <summary>Soft candy shapes drifting upwards behind a screen.</summary>
    public class UIBackdrop : MonoBehaviour
    {
        private struct Shape
        {
            public RectTransform Rect;
            public Vector2 Position;
            public float Speed;
            public float Sway;
            public float SwayPhase;
            public float Spin;
            public float Rotation;
        }

        private Shape[] shapes;
        private RectTransform area;

        public static UIBackdrop Create(RectTransform parent, int count, Color[] palette, uint seed, float minSize = 40f, float maxSize = 150f, float alpha = 0.22f)
        {
            RectTransform host = UITheme.NewRect("backdrop shapes", parent);
            UITheme.Stretch(host);
            UIBackdrop backdrop = host.gameObject.AddComponent<UIBackdrop>();
            backdrop.area = host;
            backdrop.shapes = new Shape[count];
            Rng rng = new Rng(seed);
            Sprite[] sprites = { UISprites.Circle(), UISprites.Rounded(26f), UISprites.Star(), UISprites.Ring(26f), UISprites.Sparkle() };
            for (int i = 0; i < count; i++)
            {
                Sprite sprite = sprites[rng.Range(0, sprites.Length)];
                Color c = palette[rng.Range(0, palette.Length)];
                c.a = alpha * rng.Range(0.55f, 1f);
                Image image = UITheme.NewImage("shape", host, sprite, c);
                image.raycastTarget = false;
                float size = rng.Range(minSize, maxSize);
                image.rectTransform.sizeDelta = new Vector2(size, size);
                backdrop.shapes[i] = new Shape
                {
                    Rect = image.rectTransform,
                    Position = new Vector2(rng.Next(), rng.Next()),
                    Speed = rng.Range(0.012f, 0.04f),
                    Sway = rng.Range(0.01f, 0.04f),
                    SwayPhase = rng.Range(0f, MathX.Tau),
                    Spin = rng.Range(-16f, 16f),
                    Rotation = rng.Range(0f, 360f)
                };
            }
            return backdrop;
        }

        private void Update()
        {
            Rect r = area.rect;
            if (r.width < 2f) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < shapes.Length; i++)
            {
                Shape s = shapes[i];
                s.Position.y += s.Speed * dt;
                if (s.Position.y > 1.12f) s.Position.y = -0.12f;
                s.Rotation += s.Spin * dt;
                float x = s.Position.x + Mathf.Sin(Time.unscaledTime * 0.5f + s.SwayPhase) * s.Sway;
                s.Rect.anchoredPosition = new Vector2(Mathf.Lerp(r.xMin, r.xMax, x), Mathf.Lerp(r.yMin, r.yMax, s.Position.y));
                s.Rect.localRotation = Quaternion.Euler(0f, 0f, s.Rotation);
                shapes[i] = s;
            }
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
            min = Vector2.Max(min, Vector2.zero);
            max = Vector2.Min(max, Vector2.one);
            if (max.x - min.x < 0.5f || max.y - min.y < 0.5f)
            {
                min = Vector2.zero;
                max = Vector2.one;
            }
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
