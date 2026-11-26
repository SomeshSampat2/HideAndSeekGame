using UnityEngine;

namespace ChromaHide
{
    public static class MathX
    {
        public const float Tau = Mathf.PI * 2f;

        public static float Damp(float current, float target, float lambda, float dt)
        {
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-lambda * dt));
        }

        public static Vector3 Damp(Vector3 current, Vector3 target, float lambda, float dt)
        {
            float t = 1f - Mathf.Exp(-lambda * dt);
            return Vector3.LerpUnclamped(current, target, t);
        }

        public static float DampAngle(float current, float target, float lambda, float dt)
        {
            float delta = Mathf.DeltaAngle(current * Mathf.Rad2Deg, target * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            return current + delta * (1f - Mathf.Exp(-lambda * dt));
        }

        public static float SmoothStep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static Color Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.white;
            if (hex[0] == '#') hex = hex.Substring(1);
            if (hex.Length < 6) return Color.white;
            int r = System.Convert.ToInt32(hex.Substring(0, 2), 16);
            int g = System.Convert.ToInt32(hex.Substring(2, 2), 16);
            int b = System.Convert.ToInt32(hex.Substring(4, 2), 16);
            int a = hex.Length >= 8 ? System.Convert.ToInt32(hex.Substring(6, 2), 16) : 255;
            return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
        }

        public static string ToHex(Color c)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(c).ToUpperInvariant();
        }

        public static Color Shade(Color c, float amount)
        {
            return new Color(Mathf.Clamp01(c.r + amount), Mathf.Clamp01(c.g + amount), Mathf.Clamp01(c.b + amount), c.a);
        }

        public static Color ScaleRgb(Color c, float s)
        {
            return new Color(c.r * s, c.g * s, c.b * s, c.a);
        }

        public static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        public static float HorizontalDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static Color32 ToColor32(Color c)
        {
            return new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(c.a * 255f), 0, 255));
        }

        public static Color FromColor32(Color32 c)
        {
            return new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f);
        }

        public static float Luminance(Color c)
        {
            return 0.299f * c.r + 0.587f * c.g + 0.114f * c.b;
        }

        public static Vector3 ToLab(Color color)
        {
            float r = color.r;
            float g = color.g;
            float b = color.b;
            r = r > 0.04045f ? Mathf.Pow((r + 0.055f) / 1.055f, 2.4f) : r / 12.92f;
            g = g > 0.04045f ? Mathf.Pow((g + 0.055f) / 1.055f, 2.4f) : g / 12.92f;
            b = b > 0.04045f ? Mathf.Pow((b + 0.055f) / 1.055f, 2.4f) : b / 12.92f;
            float x = (r * 0.4124f + g * 0.3576f + b * 0.1805f) / 0.95047f;
            float y = r * 0.2126f + g * 0.7152f + b * 0.0722f;
            float z = (r * 0.0193f + g * 0.1192f + b * 0.9505f) / 1.08883f;
            x = x > 0.008856f ? Mathf.Pow(x, 1f / 3f) : 7.787f * x + 16f / 116f;
            y = y > 0.008856f ? Mathf.Pow(y, 1f / 3f) : 7.787f * y + 16f / 116f;
            z = z > 0.008856f ? Mathf.Pow(z, 1f / 3f) : 7.787f * z + 16f / 116f;
            return new Vector3(116f * y - 16f, 500f * (x - y), 200f * (y - z));
        }

        public static float LabDistance(Color a, Color b)
        {
            Vector3 la = ToLab(a);
            Vector3 lb = ToLab(b);
            return Vector3.Distance(la, lb);
        }

        public static Color Hsv(float h, float s, float v)
        {
            return Color.HSVToRGB(Mathf.Repeat(h, 1f), Mathf.Clamp01(s), Mathf.Clamp01(v));
        }

        public static void Hsv(Color c, out float h, out float s, out float v)
        {
            Color.RGBToHSV(c, out h, out s, out v);
        }

        public static string FormatTime(float seconds)
        {
            seconds = Mathf.Max(0f, seconds);
            int total = Mathf.CeilToInt(seconds);
            return (total / 60).ToString("0") + ":" + (total % 60).ToString("00");
        }

        public static float PingPong(float t, float len)
        {
            t = Mathf.Repeat(t, len * 2f);
            return len - Mathf.Abs(t - len);
        }

        public static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t)
        {
            float u = 1f - t;
            return u * u * a + 2f * u * t * b + t * t * c;
        }
    }

    public class Rng
    {
        private uint state;

        public Rng(uint seed)
        {
            state = seed == 0 ? 0x9E3779B9u : seed;
        }

        public float Next()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xFFFFFF) / 16777215f;
        }

        public float Range(float a, float b)
        {
            return a + (b - a) * Next();
        }

        public int Range(int a, int bExclusive)
        {
            return a + Mathf.FloorToInt(Next() * (bExclusive - a));
        }

        public bool Chance(float p)
        {
            return Next() < p;
        }

        public Color ColorVary(Color baseColor, float hueJitter, float satJitter, float valJitter)
        {
            MathX.Hsv(baseColor, out float h, out float s, out float v);
            h = Mathf.Repeat(h + Range(-hueJitter, hueJitter), 1f);
            s = Mathf.Clamp01(s + Range(-satJitter, satJitter));
            v = Mathf.Clamp01(v + Range(-valJitter, valJitter));
            return MathX.Hsv(h, s, v);
        }
    }
}
