using System;
using System.IO;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// Small CPU raster surface used to author the canvas-style textures the web build drew
    /// with 2D canvas: damask, checkerboard marble, rugs, portraits and weave normals.
    /// </summary>
    public class PixelCanvas
    {
        public readonly int Width;
        public readonly int Height;
        public readonly Color[] Pixels;

        public PixelCanvas(int width, int height, Color fill)
        {
            Width = width;
            Height = height;
            Pixels = new Color[width * height];
            for (int i = 0; i < Pixels.Length; i++) Pixels[i] = fill;
        }

        public Color Get(int x, int y)
        {
            if (x < 0) x = 0;
            if (y < 0) y = 0;
            if (x >= Width) x = Width - 1;
            if (y >= Height) y = Height - 1;
            return Pixels[y * Width + x];
        }

        public void Set(int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            Pixels[y * Width + x] = c;
        }

        public void Blend(int x, int y, Color c, float alpha)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return;
            if (alpha <= 0f) return;
            int i = y * Width + x;
            Color dst = Pixels[i];
            float a = Mathf.Clamp01(alpha);
            Pixels[i] = new Color(
                dst.r + (c.r - dst.r) * a,
                dst.g + (c.g - dst.g) * a,
                dst.b + (c.b - dst.b) * a,
                dst.a + (c.a - dst.a) * a);
        }

        public void FillRect(int x0, int y0, int w, int h, Color c)
        {
            for (int y = y0; y < y0 + h; y++)
            for (int x = x0; x < x0 + w; x++)
                Set(x, y, c);
        }

        public void StrokeRect(int x0, int y0, int w, int h, Color c, int thickness)
        {
            FillRect(x0, y0, w, thickness, c);
            FillRect(x0, y0 + h - thickness, w, thickness, c);
            FillRect(x0, y0, thickness, h, c);
            FillRect(x0 + w - thickness, y0, thickness, h, c);
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color c, float alpha = 1f, float softness = 1.5f)
        {
            int x0 = Mathf.FloorToInt(cx - rx - softness);
            int x1 = Mathf.CeilToInt(cx + rx + softness);
            int y0 = Mathf.FloorToInt(cy - ry - softness);
            int y1 = Mathf.CeilToInt(cy + ry + softness);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01((1f - d) * rx / Mathf.Max(0.001f, softness));
                if (a > 0f) Blend(x, y, c, a * alpha);
            }
        }

        public void Ring(float cx, float cy, float rx, float ry, float thickness, Color c, float alpha = 1f)
        {
            int x0 = Mathf.FloorToInt(cx - rx - thickness);
            int x1 = Mathf.CeilToInt(cx + rx + thickness);
            int y0 = Mathf.FloorToInt(cy - ry - thickness);
            int y1 = Mathf.CeilToInt(cy + ry + thickness);
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x - cx) / rx;
                float dy = (y - cy) / ry;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float edge = Mathf.Abs(d - 1f) * Mathf.Min(rx, ry);
                float a = Mathf.Clamp01(1f - edge / thickness);
                if (a > 0f) Blend(x, y, c, a * alpha);
            }
        }

        public void Line(float ax, float ay, float bx, float by, float width, Color c, float alpha = 1f)
        {
            float dx = bx - ax;
            float dy = by - ay;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            int steps = Mathf.CeilToInt(len);
            if (steps <= 0) return;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Ellipse(ax + dx * t, ay + dy * t, width * 0.5f, width * 0.5f, c, alpha, 1.2f);
            }
        }

        public void Quadratic(float ax, float ay, float bx, float by, float cx, float cy, float width, Color c, float alpha = 1f)
        {
            int steps = Mathf.CeilToInt(Mathf.Max(Mathf.Abs(cx - ax), Mathf.Abs(cy - ay)) * 0.75f);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float u = 1f - t;
                float x = u * u * ax + 2f * u * t * bx + t * t * cx;
                float y = u * u * ay + 2f * u * t * by + t * t * cy;
                Ellipse(x, y, width * 0.5f, width * 0.5f, c, alpha, 1.1f);
            }
        }

        public void AddNoise(Rng rng, float amount)
        {
            for (int i = 0; i < Pixels.Length; i++)
            {
                float n = (rng.Next() - 0.5f) * amount;
                Color c = Pixels[i];
                Pixels[i] = new Color(Mathf.Clamp01(c.r + n), Mathf.Clamp01(c.g + n), Mathf.Clamp01(c.b + n), c.a);
            }
        }

        public void Vignette(float strength)
        {
            float cx = Width * 0.5f;
            float cy = Height * 0.5f;
            float maxD = Mathf.Sqrt(cx * cx + cy * cy);
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / maxD;
                float k = 1f - Mathf.SmoothStep(0.45f, 1f, d) * strength;
                int i = y * Width + x;
                Color c = Pixels[i];
                Pixels[i] = new Color(c.r * k, c.g * k, c.b * k, c.a);
            }
        }

        public Texture2D ToTexture(string name, bool repeat, bool linear = false)
        {
            Texture2D tex = new Texture2D(Width, Height, TextureFormat.RGBA32, true, linear);
            tex.name = name;
            tex.SetPixels(Pixels);
            tex.Apply(true, false);
            tex.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            tex.anisoLevel = 4;
            return tex;
        }

        public void SavePng(string path)
        {
            Texture2D tex = ToTexture(Path.GetFileNameWithoutExtension(path), true);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }
    }

    public static class TextureFactory
    {
        public static PixelCanvas Damask(Color baseColor, Color ornament, Color accent, uint seed, int size = 512)
        {
            PixelCanvas c = new PixelCanvas(size, size, baseColor);
            Rng rng = new Rng(seed);

            // woven ground
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float weave = Mathf.Sin(x * 1.7f) * 0.008f + Mathf.Sin(y * 1.3f) * 0.006f;
                float grain = (rng.Next() - 0.5f) * 0.02f;
                Color g = baseColor * (1f + weave + grain);
                g.a = 1f;
                c.Set(x, y, g);
            }

            // one mirrored palmette motif, stamped on a half-drop grid
            PixelCanvas motif = new PixelCanvas(size, size, new Color(0, 0, 0, 0));
            DrawDamaskMotif(motif, size * 0.5f, size * 0.5f, size * 0.34f, ornament, accent);

            for (int gy = -1; gy <= 1; gy++)
            for (int gx = -1; gx <= 1; gx++)
            {
                float ox = gx * size;
                float oy = gy * size;
                Stamp(c, motif, ox, oy, 0.72f);
                Stamp(c, motif, ox + size * 0.5f, oy + size * 0.5f, 0.72f);
            }

            c.AddNoise(rng, 0.02f);
            return c;
        }

        private static void Stamp(PixelCanvas dst, PixelCanvas src, float offsetX, float offsetY, float alpha)
        {
            for (int y = 0; y < src.Height; y++)
            for (int x = 0; x < src.Width; x++)
            {
                Color s = src.Pixels[y * src.Width + x];
                if (s.a <= 0.001f) continue;
                int dx = Mathf.RoundToInt(x + offsetX);
                int dy = Mathf.RoundToInt(y + offsetY);
                if (dx < 0) dx += dst.Width;
                if (dy < 0) dy += dst.Height;
                if (dx >= dst.Width) dx -= dst.Width;
                if (dy >= dst.Height) dy -= dst.Height;
                dst.Blend(dx, dy, s, s.a * alpha);
            }
        }

        private static void DrawDamaskMotif(PixelCanvas c, float cx, float cy, float s, Color ornament, Color accent)
        {
            // stem
            c.Line(cx, cy - s * 1.15f, cx, cy + s * 1.1f, s * 0.055f, ornament, 0.85f);
            // crown
            c.Ellipse(cx, cy + s * 1.18f, s * 0.075f, s * 0.16f, accent, 0.8f);
            c.Ellipse(cx, cy + s * 1.3f, s * 0.035f, s * 0.09f, accent, 0.7f);
            for (int side = -1; side <= 1; side += 2)
            {
                float sx = cx + side * s * 0.0f;
                // five pairs of acanthus leaves
                for (int i = 0; i < 5; i++)
                {
                    float t = i / 4f;
                    float y = cy + s * (0.75f - t * 1.55f);
                    float reach = s * (0.18f + 0.26f * Mathf.Sin(t * Mathf.PI));
                    float drop = s * (0.1f + 0.16f * t);
                    c.Quadratic(sx, y, sx + side * reach * 0.85f, y + drop * 0.4f, sx + side * reach, y + drop, s * 0.13f, ornament, 0.75f);
                    c.Quadratic(sx, y - s * 0.05f, sx + side * reach * 0.45f, y - drop * 0.9f, sx + side * reach * 0.55f, y - drop * 1.25f, s * 0.075f, ornament, 0.55f);
                    c.Ellipse(sx + side * reach * 0.9f, y + drop * 0.9f, s * 0.035f, s * 0.06f, accent, 0.5f);
                }
                // scroll volutes at the base
                c.Ring(cx + side * s * 0.2f, cy - s * 0.95f, s * 0.16f, s * 0.12f, s * 0.035f, ornament, 0.6f);
                c.Ellipse(cx + side * s * 0.2f, cy - s * 0.95f, s * 0.05f, s * 0.05f, accent, 0.5f);
                // side sprigs
                c.Line(cx + side * s * 0.04f, cy + s * 0.35f, cx + side * s * 0.36f, cy + s * 0.62f, s * 0.03f, ornament, 0.5f);
                c.Ellipse(cx + side * s * 0.38f, cy + s * 0.66f, s * 0.045f, s * 0.09f, ornament, 0.6f);
            }
            // diamond halo
            c.Ring(cx, cy, s * 0.62f, s * 0.78f, s * 0.022f, accent, 0.28f);
        }

        public static PixelCanvas CheckerMarble(int size = 1024, int tiles = 8)
        {
            PixelCanvas c = new PixelCanvas(size, size, new Color(0.82f, 0.8f, 0.74f));
            Rng rng = new Rng(77);
            float tile = size / (float)tiles;
            for (int ty = 0; ty < tiles; ty++)
            for (int tx = 0; tx < tiles; tx++)
            {
                bool dark = (tx + ty) % 2 == 0;
                Color baseColor = dark ? new Color(0.075f, 0.07f, 0.065f) : new Color(0.84f, 0.82f, 0.76f);
                float variation = rng.Range(-0.03f, 0.03f);
                int x0 = Mathf.RoundToInt(tx * tile);
                int y0 = Mathf.RoundToInt(ty * tile);
                int x1 = Mathf.RoundToInt((tx + 1) * tile);
                int y1 = Mathf.RoundToInt((ty + 1) * tile);
                for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float u = (x - x0) / tile;
                    float v = (y - y0) / tile;
                    float n = Mathf.PerlinNoise(u * 4f + tx * 7.3f, v * 4f + ty * 3.1f);
                    float vein = Mathf.Abs(Mathf.Sin((u * 2.2f + v * 1.1f + n * 1.6f) * Mathf.PI * 3f));
                    vein = Mathf.Pow(1f - vein, 12f) * (dark ? 0.28f : 0.5f);
                    float cloud = (Mathf.PerlinNoise(u * 2f + 11f, v * 2f + 3f) - 0.5f) * 0.09f;
                    Color col = baseColor * (1f + variation + cloud);
                    col = Color.Lerp(col, dark ? new Color(0.55f, 0.52f, 0.46f) : new Color(0.45f, 0.43f, 0.4f), vein);
                    c.Set(x, y, new Color(col.r, col.g, col.b, 1f));
                }
                // grout
                Color grout = new Color(0.28f, 0.26f, 0.23f);
                for (int i = 0; i < 2; i++)
                {
                    for (int x = x0; x < x1; x++)
                    {
                        c.Blend(x, y0 + i, grout, 0.6f);
                        c.Blend(x, y1 - 1 - i, grout, 0.6f);
                    }
                    for (int y = y0; y < y1; y++)
                    {
                        c.Blend(x0 + i, y, grout, 0.6f);
                        c.Blend(x1 - 1 - i, y, grout, 0.6f);
                    }
                }
            }
            c.AddNoise(rng, 0.012f);
            return c;
        }

        public static PixelCanvas CandyChecker(Color a, Color b, uint seed, int size = 512, int tiles = 8)
        {
            PixelCanvas c = new PixelCanvas(size, size, a);
            Rng rng = new Rng(seed);
            float tile = size / (float)tiles;
            Color grout = Color.Lerp(a, Color.white, 0.6f);
            for (int ty = 0; ty < tiles; ty++)
            for (int tx = 0; tx < tiles; tx++)
            {
                Color baseColor = (tx + ty) % 2 == 0 ? a : b;
                int x0 = Mathf.RoundToInt(tx * tile);
                int y0 = Mathf.RoundToInt(ty * tile);
                int x1 = Mathf.RoundToInt((tx + 1) * tile);
                int y1 = Mathf.RoundToInt((ty + 1) * tile);
                for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float u = (x - x0) / tile;
                    float v = (y - y0) / tile;
                    float cloud = (Mathf.PerlinNoise(u * 2f + tx * 5.1f, v * 2f + ty * 2.7f) - 0.5f) * 0.05f;
                    float gloss = Mathf.Clamp01(1f - (u + v) * 1.1f) * 0.06f;
                    Color col = baseColor * (1f + cloud) + Color.white * gloss;
                    c.Set(x, y, new Color(Mathf.Clamp01(col.r), Mathf.Clamp01(col.g), Mathf.Clamp01(col.b), 1f));
                }
                for (int i = 0; i < 2; i++)
                {
                    for (int x = x0; x < x1; x++)
                    {
                        c.Blend(x, y0 + i, grout, 0.55f);
                        c.Blend(x, y1 - 1 - i, grout, 0.55f);
                    }
                    for (int y = y0; y < y1; y++)
                    {
                        c.Blend(x0 + i, y, grout, 0.55f);
                        c.Blend(x1 - 1 - i, y, grout, 0.55f);
                    }
                }
            }
            c.AddNoise(rng, 0.01f);
            return c;
        }

        private static void WriteMissing(string folder, string file, System.Func<PixelCanvas> make)
        {
            string path = Path.Combine(folder, file);
            if (!File.Exists(path)) make().SavePng(path);
        }

        public static void GenerateCandy(string folder)
        {
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            WriteMissing(folder, "checker_pink.png", () => CandyChecker(MathX.Hex("#FF8FBF"), MathX.Hex("#FFF3F8"), 31));
            WriteMissing(folder, "checker_mint.png", () => CandyChecker(MathX.Hex("#4FD9B0"), MathX.Hex("#F2FFF9"), 33));
            WriteMissing(folder, "checker_sun.png", () => CandyChecker(MathX.Hex("#FFB02E"), MathX.Hex("#FFF4D6"), 35));
            WriteMissing(folder, "rug_candy_pink.png", () => Rug(MathX.Hex("#FF6FA8"), MathX.Hex("#7A2BD9"), MathX.Hex("#FFD23F"), MathX.Hex("#FFF1B8"), 14));
            WriteMissing(folder, "rug_candy_teal.png", () => Rug(MathX.Hex("#19C7B8"), MathX.Hex("#1B4FD6"), MathX.Hex("#FFD23F"), MathX.Hex("#FFF8D0"), 16));
            WriteMissing(folder, "rug_candy_violet.png", () => Rug(MathX.Hex("#8B5CFF"), MathX.Hex("#FF4FA3"), MathX.Hex("#FFE066"), MathX.Hex("#FFFFFF"), 18));
        }

        public static PixelCanvas MarbleInlay(int size = 512)
        {
            PixelCanvas c = new PixelCanvas(size, size, new Color(0.78f, 0.75f, 0.68f));
            Rng rng = new Rng(1234);
            float cx = size * 0.5f;
            float cy = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size;
                float v = y / (float)size;
                float n = Mathf.PerlinNoise(u * 6f, v * 6f);
                float vein = Mathf.Pow(1f - Mathf.Abs(Mathf.Sin((u * 1.3f + v * 0.7f + n) * Mathf.PI * 4f)), 10f);
                Color col = Color.Lerp(new Color(0.78f, 0.75f, 0.68f), new Color(0.35f, 0.33f, 0.3f), vein * 0.55f);
                c.Set(x, y, col);
            }
            // gold compass rose
            Color gold = new Color(0.62f, 0.47f, 0.19f);
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * MathX.Tau;
                float a2 = a + MathX.Tau / 32f;
                c.Line(cx, cy, cx + Mathf.Cos(a) * size * 0.44f, cy + Mathf.Sin(a) * size * 0.44f, size * 0.006f, gold, 0.65f);
                c.Line(cx + Mathf.Cos(a) * size * 0.18f, cy + Mathf.Sin(a) * size * 0.18f,
                    cx + Mathf.Cos(a2) * size * 0.42f, cy + Mathf.Sin(a2) * size * 0.42f, size * 0.004f, gold, 0.45f);
            }
            c.Ring(cx, cy, size * 0.34f, size * 0.34f, size * 0.01f, gold, 0.7f);
            c.Ring(cx, cy, size * 0.18f, size * 0.18f, size * 0.006f, gold, 0.6f);
            c.Ellipse(cx, cy, size * 0.055f, size * 0.055f, gold, 0.7f);
            c.AddNoise(rng, 0.015f);
            return c;
        }

        public static PixelCanvas Rug(Color field, Color border, Color accent, Color light, uint seed, int width = 1024, int height = 512)
        {
            PixelCanvas c = new PixelCanvas(width, height, field);
            Rng rng = new Rng(seed);
            // wool ground
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float n = (rng.Next() - 0.5f) * 0.06f;
                Color col = field * (1f + n);
                c.Set(x, y, col);
            }
            // border bands
            c.StrokeRect(10, 10, width - 20, height - 20, border, 34);
            c.StrokeRect(52, 52, width - 104, height - 104, accent, 7);
            c.StrokeRect(66, 66, width - 132, height - 132, border, 4);
            c.StrokeRect(80, 80, width - 160, height - 160, accent, 3);

            // border rosettes
            int count = 14;
            for (int i = 0; i < count; i++)
            {
                float t = (i + 0.5f) / count;
                float x = Mathf.Lerp(80, width - 80, t);
                DrawRosette(c, x, 33, 9, accent, light);
                DrawRosette(c, x, height - 33, 9, accent, light);
            }
            int countV = 6;
            for (int i = 0; i < countV; i++)
            {
                float t = (i + 0.5f) / countV;
                float y = Mathf.Lerp(80, height - 80, t);
                DrawRosette(c, 33, y, 9, accent, light);
                DrawRosette(c, width - 33, y, 9, accent, light);
            }

            // central medallion
            float cx = width * 0.5f;
            float cy = height * 0.5f;
            c.Ellipse(cx, cy, 168, 118, border, 0.9f);
            c.Ellipse(cx, cy, 154, 106, accent, 0.35f);
            c.Ring(cx, cy, 150, 102, 6, accent, 0.8f);
            c.Ring(cx, cy, 118, 78, 3, light, 0.55f);
            for (int i = 0; i < 16; i++)
            {
                float a = i / 16f * MathX.Tau;
                float x = cx + Mathf.Cos(a) * 118f;
                float y = cy + Mathf.Sin(a) * 78f;
                c.Ellipse(x, y, 10, 10, light, 0.35f);
            }
            DrawRosette(c, cx, cy, 32, accent, light);
            c.Ellipse(cx, cy, 10, 10, light, 0.75f);

            // corner spandrels
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            {
                float x = cx + sx * 300f;
                float y = cy + sy * 150f;
                c.Ellipse(x, y, 52, 38, border, 0.8f);
                c.Ring(x, y, 44, 32, 3, accent, 0.7f);
                DrawRosette(c, x, y, 16, accent, light);
            }

            // lattice field
            for (int i = -12; i < 26; i++)
            {
                c.Line(i * 52, 0, i * 52 + height, height, 2f, accent, 0.18f);
                c.Line(i * 52, height, i * 52 + height, 0, 2f, accent, 0.18f);
            }

            c.AddNoise(rng, 0.05f);
            c.Vignette(0.25f);
            return c;
        }

        private static void DrawRosette(PixelCanvas c, float x, float y, float r, Color accent, Color light)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * MathX.Tau;
                c.Ellipse(x + Mathf.Cos(a) * r * 0.55f, y + Mathf.Sin(a) * r * 0.55f, r * 0.28f, r * 0.28f, accent, 0.8f);
            }
            c.Ellipse(x, y, r * 0.3f, r * 0.3f, light, 0.75f);
            c.Ring(x, y, r * 0.75f, r * 0.75f, 1.6f, accent, 0.6f);
        }

        public static PixelCanvas Portrait(int variant, int width = 256, int height = 320)
        {
            Rng rng = new Rng((uint)(991 + variant * 137));
            Color bg = new Color(0.1f, 0.07f, 0.045f);
            PixelCanvas c = new PixelCanvas(width, height, bg);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)width;
                float v = y / (float)height;
                float glow = Mathf.Clamp01(1f - Mathf.Sqrt((u - 0.52f) * (u - 0.52f) * 1.6f + (v - 0.35f) * (v - 0.35f)));
                Color col = Color.Lerp(bg, new Color(0.24f, 0.16f, 0.09f), glow * 0.75f);
                c.Set(x, y, col);
            }
            float cx = width * 0.5f;
            float headY = height * 0.36f;
            float headR = width * 0.19f;
            Color skin = new Color(0.66f, 0.5f, 0.38f);
            Color shadowSkin = new Color(0.34f, 0.24f, 0.18f);
            Color hair = new Color(0.11f, 0.08f, 0.06f);
            Color coat = variant % 3 == 0 ? new Color(0.22f, 0.08f, 0.08f) : variant % 3 == 1 ? new Color(0.08f, 0.12f, 0.2f) : new Color(0.1f, 0.14f, 0.1f);
            // shoulders
            for (int y = Mathf.RoundToInt(headY + headR * 1.3f); y < height; y++)
            {
                float t = (y - (headY + headR * 1.3f)) / (height - headY);
                float half = Mathf.Lerp(width * 0.22f, width * 0.42f, t);
                for (int x = 0; x < width; x++)
                {
                    float d = Mathf.Abs(x - cx) / half;
                    if (d < 1f)
                    {
                        float shade = 0.8f + (1f - d) * 0.25f;
                        c.Set(x, y, new Color(coat.r * shade, coat.g * shade, coat.b * shade));
                    }
                }
            }
            // neck and face
            c.Ellipse(cx, headY + headR * 0.95f, headR * 0.35f, headR * 0.45f, shadowSkin);
            c.Ellipse(cx, headY, headR, headR * 1.2f, skin);
            c.Ellipse(cx - headR * 0.28f, headY + headR * 0.1f, headR * 0.55f, headR * 0.85f, new Color(0.78f, 0.6f, 0.46f), 0.55f);
            c.Ellipse(cx + headR * 0.45f, headY + headR * 0.25f, headR * 0.45f, headR * 0.8f, shadowSkin, 0.3f);
            // hair
            c.Ellipse(cx, headY - headR * 0.62f, headR * 1.04f, headR * 0.62f, hair);
            c.Ellipse(cx - headR * 0.85f, headY - headR * 0.1f, headR * 0.24f, headR * 0.7f, hair);
            c.Ellipse(cx + headR * 0.85f, headY - headR * 0.1f, headR * 0.24f, headR * 0.7f, hair);
            // simple features
            Color feature = new Color(0.18f, 0.12f, 0.09f);
            c.Ellipse(cx - headR * 0.38f, headY - headR * 0.05f, headR * 0.1f, headR * 0.055f, feature, 0.85f);
            c.Ellipse(cx + headR * 0.38f, headY - headR * 0.05f, headR * 0.1f, headR * 0.055f, feature, 0.85f);
            c.Line(cx, headY + headR * 0.08f, cx + headR * 0.06f, headY + headR * 0.38f, 2f, shadowSkin, 0.5f);
            c.Line(cx - headR * 0.24f, headY + headR * 0.58f, cx + headR * 0.24f, headY + headR * 0.58f, 2.2f, new Color(0.42f, 0.16f, 0.14f), 0.6f);
            // craquelure
            for (int i = 0; i < 26; i++)
            {
                float x = rng.Range(0f, width);
                float y = rng.Range(0f, height);
                float len = rng.Range(4f, 20f);
                float a = rng.Range(0f, MathX.Tau);
                c.Line(x, y, x + Mathf.Cos(a) * len, y + Mathf.Sin(a) * len, 0.8f, new Color(0.05f, 0.04f, 0.03f), 0.25f);
            }
            c.Vignette(0.55f);
            c.AddNoise(rng, 0.03f);
            return c;
        }

        public static PixelCanvas WeaveNormal(int size = 256)
        {
            float[] height = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size * MathX.Tau;
                float v = y / (float)size * MathX.Tau;
                height[y * size + x] = Mathf.Sin(u * 24f) * Mathf.Sin(v * 24f) * 0.5f + Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.5f;
            }
            return NormalFromHeight(height, size, size, 1.2f);
        }

        public static PixelCanvas BrushedMetalNormal(int size = 256)
        {
            float[] height = new float[size * size];
            Rng rng = new Rng(55);
            for (int y = 0; y < size; y++)
            {
                float row = rng.Range(-1f, 1f);
                for (int x = 0; x < size; x++)
                {
                    float streak = Mathf.Sin(y * 1.7f + Mathf.PerlinNoise(x * 0.02f, y * 0.3f) * 3f) * 0.15f;
                    height[y * size + x] = row * 0.4f + streak + Mathf.PerlinNoise(x * 0.08f, y * 0.6f) * 0.4f;
                }
            }
            return NormalFromHeight(height, size, size, 0.6f);
        }

        public static PixelCanvas NormalFromHeight(float[] height, int width, int heightPx, float strength)
        {
            PixelCanvas c = new PixelCanvas(width, heightPx, new Color(0.5f, 0.5f, 1f));
            for (int y = 0; y < heightPx; y++)
            for (int x = 0; x < width; x++)
            {
                float hL = height[y * width + Mathf.Max(0, x - 1)];
                float hR = height[y * width + Mathf.Min(width - 1, x + 1)];
                float hD = height[Mathf.Max(0, y - 1) * width + x];
                float hU = height[Mathf.Min(heightPx - 1, y + 1) * width + x];
                Vector3 n = new Vector3((hL - hR) * strength, (hD - hU) * strength, 1f).normalized;
                c.Set(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
            }
            return c;
        }

        public static PixelCanvas SoftCircle(int size = 64, Color? tint = null)
        {
            Color c0 = tint ?? Color.white;
            PixelCanvas c = new PixelCanvas(size, size, new Color(0, 0, 0, 0));
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - half) * (x - half) + (y - half) * (y - half)) / half;
                float a = Mathf.Clamp01(1f - d);
                a = a * a * (3f - 2f * a);
                c.Set(x, y, new Color(c0.r, c0.g, c0.b, a));
            }
            return c;
        }

        public static PixelCanvas RoundedRect(int size, int radius, Color fill, Color border, int borderWidth)
        {
            PixelCanvas c = new PixelCanvas(size, size, new Color(0, 0, 0, 0));
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (size - radius - 1)));
                float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (size - radius - 1)));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float inside = 1f - Mathf.Clamp01(d - radius + 0.5f);
                if (inside <= 0f) continue;
                float edge = Mathf.Clamp01((d - radius + borderWidth) / Mathf.Max(1f, borderWidth));
                Color col = Color.Lerp(border, fill, edge);
                col.a = inside * (border.a > 0f ? 1f : fill.a);
                c.Set(x, y, col);
            }
            return c;
        }

        public static PixelCanvas VerticalGradient(int width, int height, Color top, Color bottom)
        {
            PixelCanvas c = new PixelCanvas(width, height, top);
            for (int y = 0; y < height; y++)
            {
                Color col = Color.Lerp(bottom, top, y / (float)(height - 1));
                for (int x = 0; x < width; x++) c.Set(x, y, col);
            }
            return c;
        }


        public static PixelCanvas DaySky(int width = 512, int height = 512)
        {
            PixelCanvas c = new PixelCanvas(width, height, new Color(0.56f, 0.78f, 0.98f));
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float v = y / (float)(height - 1);
                Color col = Color.Lerp(new Color(0.38f, 0.65f, 0.96f), new Color(0.82f, 0.93f, 1f), v);
                float cloud = Mathf.PerlinNoise(x * 0.018f + 13f, y * 0.028f + 7f);
                cloud = Mathf.SmoothStep(0.46f, 0.78f, cloud);
                float wisp = Mathf.PerlinNoise(x * 0.045f + 4f, y * 0.018f + 19f) * 0.22f;
                col = Color.Lerp(col, Color.white, Mathf.Clamp01(cloud * 0.72f + wisp * v));
                c.Set(x, y, col);
            }
            return c;
        }

        public static PixelCanvas NightSky(int width = 512, int height = 512)
        {
            PixelCanvas c = new PixelCanvas(width, height, new Color(0.02f, 0.03f, 0.06f));
            Rng rng = new Rng(4242);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float v = y / (float)(height - 1);
                Color col = Color.Lerp(new Color(0.006f, 0.009f, 0.02f), new Color(0.016f, 0.032f, 0.075f), v);
                float cloud = Mathf.PerlinNoise(x * 0.011f, y * 0.021f);
                col *= 0.86f + cloud * 0.24f;
                c.Set(x, y, col);
            }
            for (int i = 0; i < 380; i++)
            {
                int x = rng.Range(0, width);
                int y = rng.Range(Mathf.RoundToInt(height * 0.2f), height);
                float b = rng.Range(0.25f, 1f);
                c.Blend(x, y, new Color(b, b, Mathf.Min(1f, b * 1.06f), 1f), 0.85f);
                if (b > 0.82f)
                {
                    c.Blend(x + 1, y, new Color(b * 0.5f, b * 0.5f, b * 0.6f, 1f), 0.5f);
                    c.Blend(x, y + 1, new Color(b * 0.5f, b * 0.5f, b * 0.6f, 1f), 0.5f);
                }
            }
            float mx = width * 0.76f;
            float my = height * 0.72f;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float d = Mathf.Sqrt((x - mx) * (x - mx) + (y - my) * (y - my)) / (width * 0.24f);
                float a = Mathf.Clamp01(1f - d);
                a = a * a * 0.32f;
                if (a > 0f) c.Blend(x, y, new Color(0.55f, 0.66f, 0.9f, 1f), a);
            }
            c.Ellipse(mx, my, width * 0.032f, width * 0.032f, new Color(0.85f, 0.89f, 1f), 1f, 1.6f);
            return c;
        }


        public static PixelCanvas Flame(int width = 128, int height = 256)
        {
            PixelCanvas c = new PixelCanvas(width, height, new Color(1f, 1f, 1f, 0f));
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u = x / (float)(width - 1);
                float v = y / (float)(height - 1);
                float taper = Mathf.Pow(Mathf.Max(0f, 1f - v), 0.52f);
                float halfWidth = 0.022f + 0.38f * taper;
                float centre = 0.5f + Mathf.Sin(v * 5.6f) * 0.035f * (1f - v);
                centre += (Mathf.PerlinNoise(v * 4.7f + 2.3f, 0.41f) - 0.5f) * 0.07f * (1f - v);
                float d = Mathf.Abs(u - centre) / Mathf.Max(0.001f, halfWidth);
                float body = 1f - Mathf.SmoothStep(0.42f, 1f, d);
                float baseFade = Mathf.SmoothStep(0f, 0.055f, v);
                float tipFade = 1f - Mathf.SmoothStep(0.94f, 1f, v);
                float ragged = 0.82f + Mathf.PerlinNoise(u * 7f + 11f, v * 9f + 4f) * 0.28f;
                float alpha = Mathf.Clamp01(body * baseFade * tipFade * ragged);
                if (alpha <= 0f) continue;
                float core = Mathf.Clamp01(1f - d * 1.35f) * Mathf.Clamp01(1.15f - v * 0.55f);
                Color col = Color.Lerp(new Color(1f, 0.82f, 0.58f), Color.white, core);
                c.Set(x, y, new Color(col.r, col.g, col.b, alpha));
            }
            return c;
        }

        public static PixelCanvas MirrorSheen(int width = 256, int height = 512)
        {
            PixelCanvas c = new PixelCanvas(width, height, new Color(0.06f, 0.07f, 0.09f));
            Rng rng = new Rng(8181);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float v = y / (float)(height - 1);
                float u = x / (float)(width - 1);
                Color top = new Color(0.055f, 0.07f, 0.1f);
                Color mid = new Color(0.16f, 0.19f, 0.23f);
                Color low = new Color(0.2f, 0.15f, 0.11f);
                Color col = v > 0.55f ? Color.Lerp(mid, low, (v - 0.55f) / 0.45f) : Color.Lerp(top, mid, v / 0.55f);
                float band = Mathf.PerlinNoise(u * 5f + 3f, v * 3f + 7f);
                col *= 0.82f + band * 0.3f;
                float streak = Mathf.Exp(-Mathf.Pow((u - 0.35f - v * 0.22f) * 7f, 2f)) * Mathf.Exp(-Mathf.Pow((v - 0.42f) * 3.2f, 2f));
                col += new Color(0.16f, 0.14f, 0.1f) * streak * 0.7f;
                c.Set(x, y, col);
            }
            c.AddNoise(rng, 0.02f);
            c.Vignette(0.35f);
            return c;
        }

        /// <summary>
        /// Generates any missing fallback textures. Existing files are left alone because the
        /// authored surface textures and museum portraits live in the same folder.
        /// </summary>
        public static void GenerateAll(string folder)
        {
            if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
            WriteMissing(folder, "damask_green.png", () => Damask(MathX.Hex("#16301f"), MathX.Hex("#4e7a58"), MathX.Hex("#d8c078"), 3));
            WriteMissing(folder, "damask_blue.png", () => Damask(MathX.Hex("#152a42"), MathX.Hex("#3e6a96"), MathX.Hex("#c9b478"), 5));
            WriteMissing(folder, "damask_red.png", () => Damask(MathX.Hex("#301315"), MathX.Hex("#6e2e32"), MathX.Hex("#c9a45a"), 9));
            WriteMissing(folder, "checker.png", () => CheckerMarble());
            WriteMissing(folder, "marble_inlay.png", () => MarbleInlay());
            WriteMissing(folder, "rug_red.png", () => Rug(MathX.Hex("#5e1c22"), MathX.Hex("#17233b"), MathX.Hex("#c5a45a"), MathX.Hex("#e0cfa8"), 4));
            WriteMissing(folder, "rug_green.png", () => Rug(MathX.Hex("#1c3a2c"), MathX.Hex("#121c17"), MathX.Hex("#b9974c"), MathX.Hex("#d9c69a"), 6));
            WriteMissing(folder, "rug_blue.png", () => Rug(MathX.Hex("#1b2d4a"), MathX.Hex("#121a28"), MathX.Hex("#b9974c"), MathX.Hex("#d6c8a8"), 8));
            for (int i = 0; i < 8; i++)
            {
                int index = i;
                WriteMissing(folder, "portrait_" + index + ".png", () => Portrait(index));
            }
            WriteMissing(folder, "weave_normal.png", () => WeaveNormal());
            WriteMissing(folder, "brushed_normal.png", () => BrushedMetalNormal());
            WriteMissing(folder, "soft_circle.png", () => SoftCircle(64));
            WriteMissing(folder, "night_sky.png", () => NightSky());
            WriteMissing(folder, "day_sky.png", () => DaySky());
            WriteMissing(folder, "mirror_sheen.png", () => MirrorSheen());
            WriteMissing(folder, "flame.png", () => Flame());
            GenerateCandy(folder);
        }
    }
}
