using System;
using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    public enum UIIcon
    {
        Brush, Dropper, Trash, Spin, Gear, Pause, Play, Check, Cross, Crosshair, Drop, Friends, Back,
        Star, Stand, Crouch, Curl, Lie, Sit, Speaker, Sparkle, Swap, Palette, Eye, Reload
    }

    public enum UIFade
    {
        Right, Left, Up, Down
    }

    /// <summary>
    /// Procedural UI art. Every sprite is white with an alpha mask so it can be tinted at the
    /// call site; shapes are signed-distance fields rasterised at 2x so edges stay crisp on
    /// high-density phones.
    /// </summary>
    public static class UISprites
    {
        public const int Scale = 2;
        private const float Ppu = 100f * Scale;
        private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        private static float Cov(float d)
        {
            return Mathf.Clamp01(0.5f - d);
        }

        private static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        private static Sprite Bake(string key, int w, int h, Func<int, int, float> alpha, Vector4 border, FilterMode filter = FilterMode.Bilinear)
        {
            if (cache.TryGetValue(key, out Sprite found) && found != null) return found;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(alpha(x, y) * 255f), 0, 255);
                px[y * w + x] = new Color32(255, 255, 255, a);
            }
            return Finish(key, w, h, px, border, filter);
        }

        private static Sprite BakeColor(string key, int w, int h, Func<int, int, Color> color, Vector4 border)
        {
            if (cache.TryGetValue(key, out Sprite found) && found != null) return found;
            Color32[] px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) px[y * w + x] = color(x, y);
            return Finish(key, w, h, px, border, FilterMode.Bilinear);
        }

        private static Sprite Finish(string key, int w, int h, Color32[] px, Vector4 border, FilterMode filter)
        {
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = key,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = filter
            };
            tex.SetPixels32(px);
            tex.Apply(false, true);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect, border);
            sprite.name = key;
            cache[key] = sprite;
            return sprite;
        }

        // ---------------------------------------------------------------- signed distance helpers

        private static float RB(float x, float y, float cx, float cy, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x - cx) - (hx - r);
            float qy = Mathf.Abs(y - cy) - (hy - r);
            float ox = Mathf.Max(qx, 0f);
            float oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        private static float Circ(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx;
            float dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float Seg(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax;
            float pay = y - ay;
            float bax = bx - ax;
            float bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-6f, bax * bax + bay * bay));
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float Taper(float x, float y, float ax, float ay, float ra, float bx, float by, float rb)
        {
            float pax = x - ax;
            float pay = y - ay;
            float bax = bx - ax;
            float bay = by - ay;
            float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-6f, bax * bax + bay * bay));
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - Mathf.Lerp(ra, rb, h);
        }

        private static float Ring(float x, float y, float cx, float cy, float r, float thickness)
        {
            return Mathf.Abs(Circ(x, y, cx, cy, r)) - thickness * 0.5f;
        }

        private static float Un(float a, float b)
        {
            return Mathf.Min(a, b);
        }

        private static float Sub(float a, float b)
        {
            return Mathf.Max(a, -b);
        }

        private static float Inter(float a, float b)
        {
            return Mathf.Max(a, b);
        }

        private static float Tri(float px, float py, Vector2 a, Vector2 b, Vector2 c)
        {
            Vector2 p = new Vector2(px, py);
            Vector2 e0 = b - a;
            Vector2 e1 = c - b;
            Vector2 e2 = a - c;
            Vector2 v0 = p - a;
            Vector2 v1 = p - b;
            Vector2 v2 = p - c;
            Vector2 pq0 = v0 - e0 * Mathf.Clamp01(Vector2.Dot(v0, e0) / Vector2.Dot(e0, e0));
            Vector2 pq1 = v1 - e1 * Mathf.Clamp01(Vector2.Dot(v1, e1) / Vector2.Dot(e1, e1));
            Vector2 pq2 = v2 - e2 * Mathf.Clamp01(Vector2.Dot(v2, e2) / Vector2.Dot(e2, e2));
            float s = Mathf.Sign(e0.x * e2.y - e0.y * e2.x);
            Vector2 d0 = new Vector2(Vector2.Dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x));
            Vector2 d1 = new Vector2(Vector2.Dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x));
            Vector2 d2 = new Vector2(Vector2.Dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x));
            float dist = Mathf.Min(d0.x, Mathf.Min(d1.x, d2.x));
            float side = Mathf.Min(d0.y, Mathf.Min(d1.y, d2.y));
            return -Mathf.Sqrt(dist) * Mathf.Sign(side);
        }

        private static float StarDist(float x, float y, int points, float outer, float inner, float round)
        {
            float rho = Mathf.Sqrt(x * x + y * y);
            float phi = Mathf.Atan2(y, x) - Mathf.PI * 0.5f;
            float sector = MathX.Tau / points;
            float local = Mathf.Abs(Mathf.Repeat(phi + sector * 0.5f, sector) - sector * 0.5f);
            float t = Mathf.Clamp01(local / (sector * 0.5f));
            float radius = Mathf.Lerp(outer - round * 1.6f, inner - round * 0.5f, t);
            return (rho - radius) * 0.78f - round;
        }

        // ---------------------------------------------------------------- shapes

        private static int Quantize(float value)
        {
            return Mathf.Max(2, Mathf.RoundToInt(value / 2f) * 2);
        }

        public static Sprite Rounded(float radius)
        {
            int q = Quantize(radius);
            int rp = q * Scale;
            int size = rp * 2 + 6;
            float half = size * 0.5f;
            return Bake("rounded_" + q, size, size,
                (x, y) => Cov(RB(x + 0.5f, y + 0.5f, half, half, half - 1f, half - 1f, rp)),
                new Vector4(rp + 2, rp + 2, rp + 2, rp + 2));
        }

        public static Sprite RoundedOutline(float radius, float thickness)
        {
            int q = Quantize(radius);
            int rp = q * Scale;
            float tp = thickness * Scale;
            int size = rp * 2 + 6;
            float half = size * 0.5f;
            return Bake("outline_" + q + "_" + thickness, size, size,
                (x, y) => Cov(Mathf.Abs(RB(x + 0.5f, y + 0.5f, half, half, half - 1f, half - 1f, rp) + tp * 0.5f) - tp * 0.5f),
                new Vector4(rp + 2, rp + 2, rp + 2, rp + 2));
        }

        public static Sprite RoundedShadow(float radius, float blur)
        {
            int q = Quantize(radius);
            int rp = q * Scale;
            int m = Mathf.RoundToInt(blur * Scale);
            int size = (rp + m) * 2 + 6;
            float half = size * 0.5f;
            float inner = half - m - 1f;
            return Bake("shadow_" + q + "_" + blur, size, size, (x, y) =>
            {
                float d = RB(x + 0.5f, y + 0.5f, half, half, inner, inner, rp);
                float a = 1f - Smooth(-m * 0.35f, m, d);
                return a * a;
            }, new Vector4(rp + m + 2, rp + m + 2, rp + m + 2, rp + m + 2));
        }

        public static Sprite Circle()
        {
            const int size = 256;
            return Bake("circle", size, size, (x, y) => Cov(Circ(x + 0.5f, y + 0.5f, size * 0.5f, size * 0.5f, size * 0.5f - 1f)), Vector4.zero);
        }

        public static Sprite Ring(float thickness)
        {
            const int size = 256;
            float tp = thickness * Scale;
            return Bake("ring_" + thickness, size, size, (x, y) => Cov(Ring(x + 0.5f, y + 0.5f, size * 0.5f, size * 0.5f, size * 0.5f - 1f - tp * 0.5f, tp)), Vector4.zero);
        }

        public static Sprite SoftCircle()
        {
            const int size = 128;
            return Bake("soft_circle", size, size, (x, y) =>
            {
                float d = Mathf.Sqrt((x + 0.5f - size * 0.5f) * (x + 0.5f - size * 0.5f) + (y + 0.5f - size * 0.5f) * (y + 0.5f - size * 0.5f)) / (size * 0.5f);
                float a = 1f - Mathf.Clamp01(d);
                return a * a * (3f - 2f * a);
            }, Vector4.zero);
        }

        public static Sprite Star()
        {
            const int size = 128;
            return Bake("star", size, size, (x, y) =>
                Cov(StarDist((x + 0.5f - size * 0.5f) / (size * 0.5f), (y + 0.5f - size * 0.5f) / (size * 0.5f), 5, 0.95f, 0.46f, 0.07f) * (size * 0.5f)), Vector4.zero);
        }

        public static Sprite Sparkle()
        {
            const int size = 96;
            return Bake("sparkle", size, size, (x, y) =>
            {
                float nx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                float ny = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                float rho = Mathf.Sqrt(nx * nx + ny * ny);
                float phi = Mathf.Atan2(ny, nx);
                float reach = Mathf.Max(0.1f, 0.96f * Mathf.Pow(Mathf.Abs(Mathf.Cos(phi * 2f)), 2.6f));
                return Cov((rho - reach) * 0.75f * (size * 0.5f));
            }, Vector4.zero);
        }

        public static Sprite Vignette()
        {
            const int size = 128;
            return Bake("vignette", size, size, (x, y) =>
            {
                float nx = (x + 0.5f - size * 0.5f) / (size * 0.5f);
                float ny = (y + 0.5f - size * 0.5f) / (size * 0.5f);
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                // Keep the screen centre clear: only the outer frame should pick up the danger tint.
                return Smooth(0.7f, 1.22f, d) * 0.95f;
            }, Vector4.zero);
        }

        public static Sprite BrushDot()
        {
            const int size = 128;
            return Bake("brush_dot", size, size, (x, y) =>
            {
                float d = Mathf.Sqrt((x + 0.5f - size * 0.5f) * (x + 0.5f - size * 0.5f) + (y + 0.5f - size * 0.5f) * (y + 0.5f - size * 0.5f)) / (size * 0.5f);
                float a = 1f - Mathf.Clamp01(d);
                return a * a * (3f - 2f * a);
            }, Vector4.zero);
        }

        public static Sprite Fade(UIFade direction)
        {
            const int length = 128;
            return Bake("fade_" + direction, direction == UIFade.Left || direction == UIFade.Right ? length : 4,
                direction == UIFade.Left || direction == UIFade.Right ? 4 : length, (x, y) =>
                {
                    float t = direction == UIFade.Right ? x / (float)(length - 1)
                        : direction == UIFade.Left ? 1f - x / (float)(length - 1)
                        : direction == UIFade.Up ? y / (float)(length - 1)
                        : 1f - y / (float)(length - 1);
                    return 1f - Smooth(0f, 1f, t);
                }, Vector4.zero);
        }

        public static Sprite Band()
        {
            const int size = 64;
            return Bake("band", size, size, (x, y) =>
            {
                float t = Mathf.Abs((x + 0.5f) / size - 0.5f) * 2f;
                float a = 1f - Smooth(0f, 1f, t);
                return a * a;
            }, Vector4.zero);
        }

        public static Sprite Checker()
        {
            const int size = 32;
            return Bake("checker", size, size, (x, y) => (x / 16 + y / 16) % 2 == 0 ? 1f : 0.55f, Vector4.zero, FilterMode.Point);
        }

        // ---------------------------------------------------------------- icons

        public static Sprite Icon(UIIcon icon)
        {
            string key = "icon_" + icon;
            if (cache.TryGetValue(key, out Sprite found) && found != null) return found;
            const int size = 128;
            float px = 2f / size;
            Func<float, float, float> sdf = IconShape(icon);
            return Bake(key, size, size, (ix, iy) =>
            {
                float x = (ix + 0.5f) / size * 2f - 1f;
                float y = (iy + 0.5f) / size * 2f - 1f;
                return Cov(sdf(x, y) / px);
            }, Vector4.zero);
        }

        private static float Gap(float u, float center, float width)
        {
            return Mathf.Abs(u - center) - width * 0.5f;
        }

        private static Func<float, float, float> IconShape(UIIcon icon)
        {
            const float k = 0.70711f;
            switch (icon)
            {
                case UIIcon.Brush:
                    return (x, y) =>
                    {
                        float u = (x + y) * k;
                        float v = (y - x) * k;
                        float bristles = Taper(u, v, -0.94f, 0f, 0.03f, -0.36f, 0f, 0.2f);
                        float ferrule = RB(u, v, -0.1f, 0f, 0.17f, 0.21f, 0.04f);
                        float handle = Taper(u, v, 0.12f, 0f, 0.13f, 0.9f, 0f, 0.09f);
                        float d = Un(Un(bristles, ferrule), handle);
                        d = Sub(d, Gap(u, -0.285f, 0.05f));
                        d = Sub(d, Gap(u, 0.085f, 0.05f));
                        return d;
                    };
                case UIIcon.Dropper:
                    return (x, y) =>
                    {
                        float u = (x + y) * k;
                        float v = (y - x) * k;
                        float tube = Taper(u, v, -0.94f, 0f, 0.02f, -0.1f, 0f, 0.14f);
                        float collar = RB(u, v, 0.04f, 0f, 0.1f, 0.26f, 0.04f);
                        float stem = RB(u, v, 0.26f, 0f, 0.14f, 0.15f, 0.04f);
                        float bulb = Circ(u, v, 0.58f, 0f, 0.3f);
                        float d = Un(Un(tube, collar), Un(stem, bulb));
                        d = Sub(d, Gap(u, -0.095f, 0.045f));
                        return d;
                    };
                case UIIcon.Trash:
                    return (x, y) =>
                    {
                        float lid = RB(x, y, 0f, 0.5f, 0.66f, 0.1f, 0.08f);
                        float knob = RB(x, y, 0f, 0.7f, 0.22f, 0.1f, 0.08f);
                        float body = RB(x, y, 0f, -0.14f, 0.5f, 0.56f, 0.12f);
                        float d = Un(Un(lid, knob), body);
                        d = Sub(d, Gap(y, 0.38f, 0.06f));
                        foreach (float sx in new[] { -0.2f, 0f, 0.2f }) d = Sub(d, RB(x, y, sx, -0.14f, 0.045f, 0.3f, 0.04f));
                        return d;
                    };
                case UIIcon.Spin:
                case UIIcon.Reload:
                    return (x, y) =>
                    {
                        float ring = Ring(x, y, 0f, 0f, 0.5f, 0.22f);
                        float rho = Mathf.Sqrt(x * x + y * y);
                        float off = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(y, x) * Mathf.Rad2Deg, 48f));
                        float wedge = (off - 30f) * Mathf.Deg2Rad * Mathf.Max(rho, 0.2f);
                        float d = Mathf.Max(ring, -wedge);
                        float a0 = 14f * Mathf.Deg2Rad;
                        float a1 = 58f * Mathf.Deg2Rad;
                        Vector2 inner = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.2f;
                        Vector2 outer = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.84f;
                        Vector2 tip = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.52f;
                        return Un(d, Tri(x, y, inner, outer, tip));
                    };
                case UIIcon.Gear:
                    return (x, y) =>
                    {
                        float d = Circ(x, y, 0f, 0f, 0.56f);
                        for (int i = 0; i < 8; i++)
                        {
                            float a = i * Mathf.PI * 0.25f;
                            float c = Mathf.Cos(a);
                            float s = Mathf.Sin(a);
                            float lx = x * c + y * s;
                            float ly = -x * s + y * c;
                            d = Un(d, RB(lx, ly, 0.66f, 0f, 0.2f, 0.15f, 0.05f));
                        }
                        return Sub(d, Circ(x, y, 0f, 0f, 0.24f));
                    };
                case UIIcon.Pause:
                    return (x, y) => Un(RB(x, y, -0.32f, 0f, 0.2f, 0.66f, 0.1f), RB(x, y, 0.32f, 0f, 0.2f, 0.66f, 0.1f));
                case UIIcon.Play:
                    return (x, y) => Tri(x, y, new Vector2(-0.38f, -0.52f), new Vector2(-0.38f, 0.52f), new Vector2(0.58f, 0f)) - 0.14f;
                case UIIcon.Check:
                    return (x, y) => Un(Seg(x, y, -0.62f, 0.02f, -0.2f, -0.44f, 0.15f), Seg(x, y, -0.2f, -0.44f, 0.64f, 0.5f, 0.15f));
                case UIIcon.Cross:
                    return (x, y) => Un(Seg(x, y, -0.5f, -0.5f, 0.5f, 0.5f, 0.15f), Seg(x, y, -0.5f, 0.5f, 0.5f, -0.5f, 0.15f));
                case UIIcon.Crosshair:
                    return (x, y) =>
                    {
                        float d = Ring(x, y, 0f, 0f, 0.5f, 0.14f);
                        d = Un(d, Circ(x, y, 0f, 0f, 0.13f));
                        d = Un(d, RB(x, y, 0f, 0.72f, 0.07f, 0.26f, 0.05f));
                        d = Un(d, RB(x, y, 0f, -0.72f, 0.07f, 0.26f, 0.05f));
                        d = Un(d, RB(x, y, 0.72f, 0f, 0.26f, 0.07f, 0.05f));
                        d = Un(d, RB(x, y, -0.72f, 0f, 0.26f, 0.07f, 0.05f));
                        return d;
                    };
                case UIIcon.Drop:
                    return (x, y) =>
                    {
                        float d = Un(Circ(x, y, 0f, -0.2f, 0.52f), Taper(x, y, 0f, -0.2f, 0.5f, 0f, 0.74f, 0.03f));
                        return Sub(d, Circ(x, y, -0.2f, -0.12f, 0.1f));
                    };
                case UIIcon.Friends:
                    return (x, y) =>
                    {
                        float back = Un(Circ(x, y, 0.4f, 0.32f, 0.2f), RB(x, y, 0.4f, -0.34f, 0.34f, 0.26f, 0.2f));
                        float front = Un(Circ(x, y, -0.2f, 0.3f, 0.26f), RB(x, y, -0.2f, -0.4f, 0.46f, 0.3f, 0.24f));
                        float gap = Sub(back, Un(Circ(x, y, -0.2f, 0.3f, 0.35f), RB(x, y, -0.2f, -0.4f, 0.55f, 0.39f, 0.3f)));
                        return Un(front, gap);
                    };
                case UIIcon.Back:
                    return (x, y) => Un(Seg(x, y, 0.24f, 0.56f, -0.3f, 0f, 0.15f), Seg(x, y, -0.3f, 0f, 0.24f, -0.56f, 0.15f));
                case UIIcon.Star:
                    return (x, y) => StarDist(x, y, 5, 0.98f, 0.48f, 0.08f);
                case UIIcon.Stand:
                    return (x, y) => Un(Un(Circ(x, y, 0f, 0.66f, 0.2f), Seg(x, y, 0f, 0.36f, 0f, -0.14f, 0.2f)),
                        Un(Un(Seg(x, y, -0.3f, 0.3f, -0.42f, -0.12f, 0.08f), Seg(x, y, 0.3f, 0.3f, 0.42f, -0.12f, 0.08f)),
                        Un(Seg(x, y, -0.12f, -0.16f, -0.12f, -0.84f, 0.1f), Seg(x, y, 0.12f, -0.16f, 0.12f, -0.84f, 0.1f))));
                case UIIcon.Crouch:
                    return (x, y) => Un(Un(Circ(x, y, 0.14f, 0.42f, 0.2f), Seg(x, y, 0.06f, 0.18f, -0.12f, -0.22f, 0.2f)),
                        Un(Un(Seg(x, y, -0.12f, -0.3f, 0.3f, -0.42f, 0.12f), Seg(x, y, 0.3f, -0.42f, 0.24f, -0.86f, 0.1f)),
                        Seg(x, y, 0.2f, 0.12f, 0.5f, -0.1f, 0.08f)));
                case UIIcon.Curl:
                    return (x, y) => Un(Circ(x, y, -0.06f, -0.12f, 0.58f), Circ(x, y, 0.44f, 0.34f, 0.22f));
                case UIIcon.Lie:
                    return (x, y) => Un(Un(Circ(x, y, -0.7f, -0.04f, 0.2f), Seg(x, y, -0.46f, -0.04f, 0.2f, -0.04f, 0.2f)),
                        Un(Seg(x, y, 0.2f, 0.06f, 0.86f, 0.06f, 0.1f), Seg(x, y, 0.2f, -0.14f, 0.86f, -0.14f, 0.1f)));
                case UIIcon.Sit:
                    return (x, y) => Un(Un(Circ(x, y, -0.12f, 0.66f, 0.2f), Seg(x, y, -0.12f, 0.38f, -0.12f, -0.2f, 0.2f)),
                        Un(Un(Seg(x, y, -0.12f, -0.28f, 0.44f, -0.28f, 0.12f), Seg(x, y, 0.44f, -0.28f, 0.44f, -0.82f, 0.1f)),
                        Seg(x, y, 0.02f, 0.28f, 0.4f, -0.08f, 0.08f)));
                case UIIcon.Speaker:
                    return (x, y) =>
                    {
                        float d = RB(x, y, -0.5f, 0f, 0.16f, 0.22f, 0.04f);
                        d = Un(d, Tri(x, y, new Vector2(-0.4f, 0.24f), new Vector2(0.06f, 0.62f), new Vector2(0.06f, -0.62f)));
                        d = Un(d, Tri(x, y, new Vector2(-0.4f, 0.24f), new Vector2(-0.4f, -0.24f), new Vector2(0.06f, -0.62f)));
                        float ang = Mathf.Abs(Mathf.Atan2(y, x - 0.06f)) * Mathf.Rad2Deg;
                        float wave1 = Ring(x, y, 0.06f, 0f, 0.4f, 0.1f);
                        float wave2 = Ring(x, y, 0.06f, 0f, 0.72f, 0.1f);
                        if (ang < 42f && x > 0.06f) d = Un(d, Un(wave1, wave2));
                        return d;
                    };
                case UIIcon.Sparkle:
                    return (x, y) =>
                    {
                        float rho = Mathf.Sqrt(x * x + y * y);
                        float phi = Mathf.Atan2(y, x);
                        float reach = Mathf.Max(0.12f, 0.94f * Mathf.Pow(Mathf.Abs(Mathf.Cos(phi * 2f)), 2.4f));
                        float big = (rho - reach) * 0.75f;
                        float sx = x - 0.62f;
                        float sy = y + 0.58f;
                        float srho = Mathf.Sqrt(sx * sx + sy * sy);
                        float sphi = Mathf.Atan2(sy, sx);
                        float sreach = Mathf.Max(0.05f, 0.3f * Mathf.Pow(Mathf.Abs(Mathf.Cos(sphi * 2f)), 2.4f));
                        return Un(big, (srho - sreach) * 0.75f);
                    };
                case UIIcon.Swap:
                    return (x, y) =>
                    {
                        float d = Un(RB(x, y, -0.3f, 0f, 0.11f, 0.5f, 0.05f), Tri(x, y, new Vector2(-0.58f, 0.34f), new Vector2(-0.02f, 0.34f), new Vector2(-0.3f, 0.78f)));
                        d = Un(d, Un(RB(x, y, 0.3f, 0f, 0.11f, 0.5f, 0.05f), Tri(x, y, new Vector2(0.58f, -0.34f), new Vector2(0.02f, -0.34f), new Vector2(0.3f, -0.78f))));
                        return d;
                    };
                case UIIcon.Palette:
                    return (x, y) =>
                    {
                        float d = Circ(x, y, 0f, 0f, 0.82f);
                        d = Sub(d, Circ(x, y, 0.5f, -0.5f, 0.24f));
                        d = Sub(d, Circ(x, y, -0.34f, 0.3f, 0.12f));
                        d = Sub(d, Circ(x, y, 0.02f, 0.46f, 0.12f));
                        d = Sub(d, Circ(x, y, 0.4f, 0.22f, 0.12f));
                        d = Sub(d, Circ(x, y, -0.4f, -0.12f, 0.12f));
                        return d;
                    };
                case UIIcon.Eye:
                    return (x, y) =>
                    {
                        float lens = Inter(Circ(x, y, 0f, -0.85f, 1.2f), Circ(x, y, 0f, 0.85f, 1.2f));
                        return Un(Sub(lens, Circ(x, y, 0f, 0f, 0.34f)), Circ(x, y, 0f, 0f, 0.17f));
                    };
                default:
                    return (x, y) => Circ(x, y, 0f, 0f, 0.7f);
            }
        }

        // ---------------------------------------------------------------- map art

        public static Sprite MapThumb(LevelId level)
        {
            return level == LevelId.Toymaker ? ToymakerThumb() : MansionThumb();
        }

        private static Color Over(Color under, Color over, float a)
        {
            return Color.Lerp(under, over, Mathf.Clamp01(a) * over.a);
        }

        private static Sprite MansionThumb()
        {
            const int w = 360;
            const int h = 232;
            Color top = MathX.Hex("#5A32E8");
            Color mid = MathX.Hex("#B04BFF");
            Color bottom = MathX.Hex("#FF6FB8");
            Color glass = MathX.Hex("#FFE9A6");
            Color glassLow = MathX.Hex("#FFB86B");
            Color frame = MathX.Hex("#2A1480");
            Color tileA = MathX.Hex("#FFF1F8");
            Color tileB = MathX.Hex("#FF9FCF");
            return BakeColor("map_mansion", w, h, (x, y) =>
            {
                float fx = x + 0.5f;
                float fy = y + 0.5f;
                float t = fy / h;
                Color c = t < 0.5f ? Color.Lerp(bottom, mid, t * 2f) : Color.Lerp(mid, top, (t - 0.5f) * 2f);
                float glow = Mathf.Clamp01(1f - Mathf.Sqrt((fx - w * 0.5f) * (fx - w * 0.5f) * 0.4f + (fy - h * 0.62f) * (fy - h * 0.62f)) / (h * 0.62f));
                c = Color.Lerp(c, MathX.Hex("#FFD98A"), glow * 0.38f);
                float floorTop = h * 0.27f;
                if (fy < floorTop)
                {
                    float depth = 1f - fy / floorTop;
                    int cell = Mathf.Max(12, Mathf.RoundToInt(22 + (1f - depth) * 22f));
                    bool alt = (Mathf.FloorToInt((fx - w * 0.5f) / cell + 100f) + Mathf.FloorToInt(fy / (cell * 0.5f))) % 2 == 0;
                    c = Color.Lerp(alt ? tileA : tileB, bottom, depth * 0.35f);
                    c = Over(c, frame, Smooth(1.5f, 0f, Mathf.Abs(fy - floorTop)) * 0.8f);
                }
                foreach (float cx in new[] { w * 0.19f, w * 0.5f, w * 0.81f })
                {
                    float hw = w * 0.085f;
                    float bottomY = h * 0.34f;
                    float topY = h * 0.78f;
                    float arch = Circ(fx, fy, cx, topY - hw, hw);
                    float d = Un(RB(fx, fy, cx, (bottomY + topY - hw) * 0.5f, hw, (topY - hw - bottomY) * 0.5f, 2f), arch);
                    c = Over(c, frame, Cov(d - 5f));
                    Color g = Color.Lerp(glassLow, glass, Mathf.Clamp01((fy - bottomY) / (topY - bottomY)));
                    c = Over(c, g, Cov(d));
                    float mull = Un(RB(fx, fy, cx, (bottomY + topY) * 0.5f, 2.2f, (topY - bottomY) * 0.5f, 1f), RB(fx, fy, cx, h * 0.55f, hw, 2.2f, 1f));
                    c = Over(c, frame, Cov(mull) * Cov(d + 4f));
                }
                foreach (Vector3 s in new[] { new Vector3(0.1f, 0.88f, 11f), new Vector3(0.34f, 0.9f, 8f), new Vector3(0.66f, 0.92f, 10f), new Vector3(0.9f, 0.86f, 12f), new Vector3(0.5f, 0.95f, 7f) })
                {
                    float sd = StarDist((fx - s.x * w) / s.z, (fy - s.y * h) / s.z, 4, 1f, 0.28f, 0.02f) * s.z;
                    c = Over(c, Color.white, Cov(sd) * 0.9f);
                }
                float corner = Cov(RB(fx, fy, w * 0.5f, h * 0.5f, w * 0.5f - 1f, h * 0.5f - 1f, 26f));
                c.a = corner;
                return c;
            }, new Vector4(0, 0, 0, 0));
        }

        private static Sprite ToymakerThumb()
        {
            const int w = 360;
            const int h = 232;
            Color skyTop = MathX.Hex("#2AB7FF");
            Color skyBottom = MathX.Hex("#9BF2D8");
            Color floorA = MathX.Hex("#FFC27B");
            Color floorB = MathX.Hex("#FFAB54");
            Color ink = MathX.Hex("#1B3C8A");
            return BakeColor("map_toymaker", w, h, (x, y) =>
            {
                float fx = x + 0.5f;
                float fy = y + 0.5f;
                float t = fy / h;
                Color c = Color.Lerp(skyBottom, skyTop, t);
                float sun = Circ(fx, fy, w * 0.82f, h * 0.78f, h * 0.1f);
                c = Over(c, MathX.Hex("#FFF2A0"), Mathf.Clamp01(1f - Smooth(0f, h * 0.2f, sun)) * 0.5f);
                c = Over(c, MathX.Hex("#FFE15C"), Cov(sun));
                float floorTop = h * 0.26f;
                if (fy < floorTop)
                {
                    c = (Mathf.FloorToInt(fx / 36f) % 2 == 0) ? floorA : floorB;
                    c = Over(c, ink, Smooth(2f, 0f, Mathf.Abs(fy - floorTop)) * 0.7f);
                }
                // stacked blocks
                float b1 = RB(fx, fy, w * 0.2f, h * 0.4f, h * 0.15f, h * 0.15f, 8f);
                float b2 = RB(fx, fy, w * 0.37f, h * 0.38f, h * 0.13f, h * 0.13f, 8f);
                float b3 = RB(fx, fy, w * 0.285f, h * 0.65f, h * 0.12f, h * 0.12f, 8f);
                float ball = Circ(fx, fy, w * 0.68f, h * 0.43f, h * 0.15f);
                float tri = Tri(fx, fy, new Vector2(w * 0.5f, h * 0.27f), new Vector2(w * 0.62f + h * 0.12f, h * 0.27f), new Vector2(w * 0.56f + h * 0.06f, h * 0.27f + h * 0.2f));
                float star = StarDist((fx - w * 0.285f) / (h * 0.13f), (fy - h * 0.86f) / (h * 0.13f), 5, 1f, 0.5f, 0.1f) * (h * 0.13f);
                c = Over(c, ink, Cov(b1 - 4f)); c = Over(c, MathX.Hex("#FF4B6E"), Cov(b1));
                c = Over(c, ink, Cov(b2 - 4f)); c = Over(c, MathX.Hex("#FFD43B"), Cov(b2));
                c = Over(c, ink, Cov(b3 - 4f)); c = Over(c, MathX.Hex("#8B5CFF"), Cov(b3));
                c = Over(c, ink, Cov(ball - 4f)); c = Over(c, MathX.Hex("#FF8F1F"), Cov(ball));
                c = Over(c, ink, Cov(tri - 4f)); c = Over(c, MathX.Hex("#3DE07F"), Cov(tri));
                c = Over(c, ink, Cov(star - 4f)); c = Over(c, MathX.Hex("#FFE15C"), Cov(star));
                float shine = Circ(fx, fy, w * 0.64f, h * 0.5f, h * 0.035f);
                c = Over(c, Color.white, Cov(shine) * 0.8f);
                float corner = Cov(RB(fx, fy, w * 0.5f, h * 0.5f, w * 0.5f - 1f, h * 0.5f - 1f, 26f));
                c.a = corner;
                return c;
            }, new Vector4(0, 0, 0, 0));
        }
    }
}
