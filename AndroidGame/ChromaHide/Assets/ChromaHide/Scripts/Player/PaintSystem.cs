using System;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// UV-space paint atlas for one character. Colours are painted into a CPU buffer and
    /// uploaded at most ten times a second, which keeps touch painting smooth on mobile.
    /// </summary>
    public class PaintSystem
    {
        public readonly int Atlas;
        public readonly Texture2D ColorTexture;
        public readonly Texture2D GlossTexture;
        public readonly Material Material;

        public Color BrushColor = MathX.Hex("#45C6FF");
        public string BrushHex = "#45C6FF";
        public float BrushSize = 0.05f;
        public float BrushOpacity = 0.55f;
        public float Roughness = 0.42f;
        public float Metalness = 0f;
        public int StrokeCount;

        private readonly Color32[] color;
        private readonly byte[] smoothness;
        private readonly byte[] metallic;
        private Color32[] glossBuffer;
        private Color32[] tileBuffer;
        private readonly int half;
        private int dirtyMask;
        private bool dirty = true;
        private float lastUpload = -1f;
        private float lastStamp = -1f;

        /// <summary>Logical-op capture hook for multiplayer replication. Null in solo play.</summary>
        public System.Action<PaintMutation> OnPaintOp;
        private int captureMuteDepth;
        public bool CaptureMuted => captureMuteDepth > 0;
        public void MuteCapture() { captureMuteDepth++; }
        public void UnmuteCapture() { captureMuteDepth = Mathf.Max(0, captureMuteDepth - 1); }
        private void Emit(PaintMutation op)
        {
            if (captureMuteDepth == 0) OnPaintOp?.Invoke(op);
        }

        public PaintSystem(int atlas, Texture2D weaveNormal)
        {
            Atlas = atlas;
            half = atlas / 2;
            color = new Color32[atlas * atlas];
            smoothness = new byte[half * half];
            metallic = new byte[half * half];

            Rng rng = new Rng(19);
            Color32 baseColor = MathX.ToColor32(MathX.Hex(GameConfig.CharacterBaseHex));
            for (int i = 0; i < color.Length; i++)
            {
                int n = Mathf.RoundToInt((rng.Next() - 0.5f) * 5f);
                color[i] = new Color32(
                    (byte)Mathf.Clamp(baseColor.r + n, 0, 255),
                    (byte)Mathf.Clamp(baseColor.g + n, 0, 255),
                    (byte)Mathf.Clamp(baseColor.b + n, 0, 255),
                    255);
            }
            for (int i = 0; i < smoothness.Length; i++) smoothness[i] = 70;
            for (int i = 0; i < metallic.Length; i++) metallic[i] = 0;

            ColorTexture = new Texture2D(atlas, atlas, TextureFormat.RGBA32, false, false)
            {
                name = "hider paint",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 2
            };
            ColorTexture.SetPixels32(color);
            ColorTexture.Apply(false, false);
            dirtyMask = 0;

            GlossTexture = new Texture2D(half, half, TextureFormat.RGBA32, false, true)
            {
                name = "hider gloss",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 1
            };
            WriteGloss();
            GlossTexture.Apply(false, false);

            Shader shader = Shader.Find("ChromaHide/CharacterPaint");
            if (shader == null) shader = Shaders.Unlit;
            Material = new Material(shader) { name = "hider paint" };
            Material.SetColor("_BaseColor", Color.white);
            Material.SetTexture("_BaseMap", ColorTexture);
            Material.SetFloat("_Shade", 0.34f);
            Material.SetFloat("_Rim", 0.055f);
            Material.SetColor("_ShadowTint", MathX.Hex("#5F7196"));
            Material.SetColor("_LightTint", MathX.Hex("#FFF0D2"));
            Material.SetColor("_RimColor", MathX.Hex("#74D8FF"));
            // The lofted body has a hard UV seam down the spine; a tangent-space normal
            // map flips there and draws a dark stripe. Keep the paint surface smooth.
            Material.SetFloat("_BumpScale", 0f);
            Material.SetFloat("_Surface", 0f);
            Material.SetFloat("_ZWrite", 1f);
            Material.SetFloat("_SrcBlend", 1f);
            Material.SetFloat("_DstBlend", 0f);
            Material.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            Material.renderQueue = 2000;
        }

        private void WriteGloss()
        {
            if (glossBuffer == null) glossBuffer = new Color32[half * half];
            for (int i = 0; i < glossBuffer.Length; i++)
                glossBuffer[i] = new Color32(metallic[i], metallic[i], metallic[i], smoothness[i]);
            GlossTexture.SetPixels32(glossBuffer);
        }

        public void SetColor(Color c)
        {
            BrushColor = c;
            BrushHex = "#" + ColorUtility.ToHtmlStringRGB(c).ToUpperInvariant();
        }

        public void SetColor(string hex)
        {
            BrushHex = hex.StartsWith("#") ? hex.ToUpperInvariant() : ("#" + hex).ToUpperInvariant();
            BrushColor = MathX.Hex(BrushHex);
        }

        public void SetBrushSize(float metres)
        {
            BrushSize = Mathf.Clamp(metres, 0.005f, 0.3f);
        }

        public void SetOpacity(float v)
        {
            BrushOpacity = Mathf.Clamp01(v);
        }

        public void SetRoughness(float v)
        {
            Roughness = Mathf.Clamp01(v);
        }

        public void SetMetalness(float v)
        {
            Metalness = Mathf.Clamp01(v);
        }

        public float RadiusPx(string partName)
        {
            PartDef part = BodyAtlas.Parts.TryGetValue(partName, out PartDef def) ? def : BodyAtlas.Parts["torso"];
            return Mathf.Max(3f, BrushSize * part.PxPerM * (Atlas / 2048f));
        }

        public void Stamp(string partName, Vector2 uv, float alphaMul = 1f)
        {
            if (!BodyAtlas.Parts.TryGetValue(partName, out PartDef part)) return;
            Emit(PaintMutation.Stamp(partName, uv, alphaMul));
            float x = uv.x * Atlas;
            float y = uv.y * Atlas;
            float r = RadiusPx(partName);
            float alpha = BrushOpacity * alphaMul;
            StampBuffer(color, Atlas, x, y, r, part, BrushColor, alpha);
            StampByte(smoothness, half, x * 0.5f, y * 0.5f, r * 0.5f, part, Roughness, alpha);
            StampByte(metallic, half, x * 0.5f, y * 0.5f, r * 0.5f, part, Metalness, alpha);
            lastStamp = Time.unscaledTime;
            dirty = true;
            StrokeCount++;
        }

        public void Stroke(string partName, Vector2 from, Vector2 to, float alphaMul = 1f)
        {
            if (!BodyAtlas.Parts.TryGetValue(partName, out PartDef part)) return;
            Emit(PaintMutation.Stroke(partName, from, to, alphaMul));
            MuteCapture();
            try
            {
            float r = RadiusPx(partName);
            float ax = from.x * Atlas;
            float ay = from.y * Atlas;
            float bx = to.x * Atlas;
            float by = to.y * Atlas;
            float dist = Mathf.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            if (dist > Mathf.Max(280f, r * 2.6f))
            {
                Stamp(partName, to, alphaMul);
                return;
            }
            float step = Mathf.Max(1.2f, r * 0.22f);
            int count = Mathf.Max(1, Mathf.CeilToInt(dist / step));
            for (int i = 0; i <= count; i++)
            {
                float t = count == 0 ? 0f : i / (float)count;
                Vector2 uv = new Vector2((ax + (bx - ax) * t) / Atlas, (ay + (by - ay) * t) / Atlas);
                Stamp(partName, uv, alphaMul);
            }
            }
            finally
            {
                UnmuteCapture();
            }
        }

        private void StampBuffer(Color32[] buffer, int size, float x, float y, float r, PartDef part, Color tint, float alpha)
        {
            int tile = size / BodyAtlas.Grid;
            int x0 = part.Col * tile;
            int y0 = part.Row * tile;
            float padF = Mathf.Max(2f, Mathf.Round(BodyAtlas.Pad * size / 2048f));
            int pad = Mathf.RoundToInt(padF);
            int bleed = Mathf.Clamp(Mathf.RoundToInt(padF * 0.45f), 2, Mathf.Max(2, pad - 1));
            int minX = Mathf.Max(x0, x0 + pad - bleed);
            int maxX = Mathf.Min(x0 + tile - 1, x0 + tile - pad + bleed);
            int minY = Mathf.Max(y0, y0 + pad - bleed);
            int maxY = Mathf.Min(y0 + tile - 1, y0 + tile - pad + bleed);

            DrawStamp(buffer, size, x, y, r, minX, maxX, minY, maxY, tint, alpha);
            if (x - minX < r) DrawStamp(buffer, size, x + tile, y, r, minX, maxX, minY, maxY, tint, alpha);
            if (maxX - x < r) DrawStamp(buffer, size, x - tile, y, r, minX, maxX, minY, maxY, tint, alpha);
            if (y - minY < r) DrawStamp(buffer, size, x, y + tile, r, minX, maxX, minY, maxY, tint, alpha);
            if (maxY - y < r) DrawStamp(buffer, size, x, y - tile, r, minX, maxX, minY, maxY, tint, alpha);
            if (ReferenceEquals(buffer, color)) dirtyMask |= 1 << (part.Row * BodyAtlas.Grid + part.Col);
        }

        private void StampByte(byte[] buffer, int size, float x, float y, float r, PartDef part, float value, float alpha)
        {
            int tile = size / BodyAtlas.Grid;
            int x0 = part.Col * tile;
            int y0 = part.Row * tile;
            float padF = Mathf.Max(2f, Mathf.Round(BodyAtlas.Pad * size / 2048f));
            int pad = Mathf.RoundToInt(padF);
            int bleed = Mathf.Clamp(Mathf.RoundToInt(padF * 0.45f), 2, Mathf.Max(2, pad - 1));
            int minX = Mathf.Max(x0, x0 + pad - bleed);
            int maxX = Mathf.Min(x0 + tile - 1, x0 + tile - pad + bleed);
            int minY = Mathf.Max(y0, y0 + pad - bleed);
            int maxY = Mathf.Min(y0 + tile - 1, y0 + tile - pad + bleed);
            byte v = (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);

            DrawStampByte(buffer, size, x, y, r, minX, maxX, minY, maxY, v, alpha);
            if (x - minX < r) DrawStampByte(buffer, size, x + tile, y, r, minX, maxX, minY, maxY, v, alpha);
            if (maxX - x < r) DrawStampByte(buffer, size, x - tile, y, r, minX, maxX, minY, maxY, v, alpha);
            if (y - minY < r) DrawStampByte(buffer, size, x, y + tile, r, minX, maxX, minY, maxY, v, alpha);
            if (maxY - y < r) DrawStampByte(buffer, size, x, y - tile, r, minX, maxX, minY, maxY, v, alpha);
        }

        private void DrawStampByte(byte[] buffer, int size, float x, float y, float r, int minX, int maxX, int minY, int maxY,
            byte value, float alpha)
        {
            int ix0 = Mathf.Max(minX, Mathf.FloorToInt(x - r));
            int ix1 = Mathf.Min(maxX, Mathf.CeilToInt(x + r));
            int iy0 = Mathf.Max(minY, Mathf.FloorToInt(y - r));
            int iy1 = Mathf.Min(maxY, Mathf.CeilToInt(y + r));
            if (ix1 < ix0 || iy1 < iy0) return;
            float invR = 1f / Mathf.Max(0.001f, r);
            for (int py = iy0; py <= iy1; py++)
            {
                float dy = py - y;
                for (int px = ix0; px <= ix1; px++)
                {
                    float dx = px - x;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * invR;
                    if (d >= 1f) continue;
                    float a = 1f - d;
                    a = a * a * (3f - 2f * a);
                    a *= alpha;
                    if (a <= 0f) continue;
                    int idx = py * size + px;
                    float c = buffer[idx];
                    buffer[idx] = (byte)Mathf.Clamp(c + (value - c) * a, 0f, 255f);
                }
            }
        }

        private void DrawStamp(Color32[] buffer, int size, float x, float y, float r, int minX, int maxX, int minY, int maxY,
            Color tint, float alpha)
        {
            int ix0 = Mathf.Max(minX, Mathf.FloorToInt(x - r));
            int ix1 = Mathf.Min(maxX, Mathf.CeilToInt(x + r));
            int iy0 = Mathf.Max(minY, Mathf.FloorToInt(y - r));
            int iy1 = Mathf.Min(maxY, Mathf.CeilToInt(y + r));
            if (ix1 < ix0 || iy1 < iy0) return;
            Color32 t = MathX.ToColor32(tint);
            float invR = 1f / Mathf.Max(0.001f, r);
            for (int py = iy0; py <= iy1; py++)
            {
                float dy = py - y;
                for (int px = ix0; px <= ix1; px++)
                {
                    float dx = px - x;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) * invR;
                    if (d >= 1f) continue;
                    float a = 1f - d;
                    a = a * a * (3f - 2f * a);
                    a *= alpha;
                    if (a <= 0f) continue;
                    int idx = py * size + px;
                    Color32 c = buffer[idx];
                    buffer[idx] = new Color32(
                        (byte)(c.r + (t.r - c.r) * a),
                        (byte)(c.g + (t.g - c.g) * a),
                        (byte)(c.b + (t.b - c.b) * a),
                        255);
                }
            }
        }

        public Color SampleColor(string partName, Vector2 uv)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(uv.x * Atlas), 0, Atlas - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(uv.y * Atlas), 0, Atlas - 1);
            return MathX.FromColor32(color[y * Atlas + x]);
        }

        public Color SamplePart(string partName, float u, float v)
        {
            if (!BodyAtlas.Parts.TryGetValue(partName, out PartDef part)) return Color.white;
            Rect rect = BodyAtlas.TileRect(part, Atlas);
            int x = Mathf.Clamp(Mathf.RoundToInt(rect.x + u * rect.width), 0, Atlas - 1);
            int y = Mathf.Clamp(Mathf.RoundToInt(rect.y + v * rect.height), 0, Atlas - 1);
            return MathX.FromColor32(color[y * Atlas + x]);
        }

        public void FillBody(string hex)
        {
            Emit(PaintMutation.FillBody(MathX.ToColor32(MathX.Hex(hex))));
            SetColor(hex);
            Color32 c = MathX.ToColor32(BrushColor);
            for (int i = 0; i < color.Length; i++) color[i] = c;
            byte s = (byte)Mathf.Clamp(Mathf.RoundToInt(Roughness * 255f), 0, 255);
            byte mt = (byte)Mathf.Clamp(Mathf.RoundToInt(Metalness * 255f), 0, 255);
            for (int i = 0; i < smoothness.Length; i++) smoothness[i] = s;
            for (int i = 0; i < metallic.Length; i++) metallic[i] = mt;
            dirtyMask = 0xFFFF;
            dirty = true;
            Flush(true);
        }

        public void FillPart(string partName, string hex)
        {
            if (!BodyAtlas.Parts.TryGetValue(partName, out PartDef part)) return;
            Emit(PaintMutation.FillPart(partName, MathX.ToColor32(MathX.Hex(hex))));
            Color32 c = MathX.ToColor32(MathX.Hex(hex));
            int tile = Atlas / BodyAtlas.Grid;
            int pad = Mathf.RoundToInt(Mathf.Max(2f, Mathf.Round(BodyAtlas.Pad * Atlas / 2048f)));
            int x0 = part.Col * tile + pad;
            int y0 = part.Row * tile + pad;
            int w = tile - pad * 2;
            for (int y = y0; y < y0 + w; y++)
            for (int x = x0; x < x0 + w; x++)
            {
                if (x < 0 || y < 0 || x >= Atlas || y >= Atlas) continue;
                color[y * Atlas + x] = c;
            }
            int h2 = half / BodyAtlas.Grid;
            int p2 = Mathf.RoundToInt(pad * 0.5f);
            int hx0 = part.Col * h2 + p2;
            int hy0 = part.Row * h2 + p2;
            int hw = h2 - p2 * 2;
            byte s = (byte)Mathf.Clamp(Mathf.RoundToInt(Roughness * 255f), 0, 255);
            byte mt = (byte)Mathf.Clamp(Mathf.RoundToInt(Metalness * 255f), 0, 255);
            for (int y = hy0; y < hy0 + hw; y++)
            for (int x = hx0; x < hx0 + hw; x++)
            {
                if (x < 0 || y < 0 || x >= half || y >= half) continue;
                smoothness[y * half + x] = s;
                metallic[y * half + x] = mt;
            }
            dirtyMask |= 1 << (part.Row * BodyAtlas.Grid + part.Col);
            dirty = true;
            StrokeCount++;
        }

        public void Reset()
        {
            Emit(PaintMutation.Reset());
            Color32 baseColor = MathX.ToColor32(MathX.Hex(GameConfig.CharacterBaseHex));
            Rng rng = new Rng(19);
            for (int i = 0; i < color.Length; i++)
            {
                int n = Mathf.RoundToInt((rng.Next() - 0.5f) * 5f);
                color[i] = new Color32(
                    (byte)Mathf.Clamp(baseColor.r + n, 0, 255),
                    (byte)Mathf.Clamp(baseColor.g + n, 0, 255),
                    (byte)Mathf.Clamp(baseColor.b + n, 0, 255),
                    255);
            }
            for (int i = 0; i < smoothness.Length; i++) smoothness[i] = 70;
            for (int i = 0; i < metallic.Length; i++) metallic[i] = 0;
            StrokeCount = 0;
            dirtyMask = 0xFFFF;
            dirty = true;
            Flush(true);
        }

        public void MarkDirty()
        {
            dirty = true;
        }

        /// <summary>Full-body fills repaint every atlas tile, so mark them all dirty.</summary>
        private void MarkAllTiles()
        {
            dirtyMask = 0xFFFF;
        }

        public void Flush(bool full)
        {
            if (full) MarkAllTiles();
            UploadDirtyTiles();
            if (full)
            {
                WriteGloss();
                GlossTexture.Apply(false, false);
            }
            lastUpload = Time.unscaledTime;
            if (full) dirty = false;
        }

        /// <summary>
        /// Uploads only the atlas tiles that changed since the last flush. Painting one limb no
        /// longer pushes the whole 1024² texture to the GPU on every throttled frame.
        /// </summary>
        private void UploadDirtyTiles()
        {
            if (dirtyMask == 0) return;
            int grid = BodyAtlas.Grid;
            int tile = Atlas / grid;
            if (tile <= 0)
            {
                dirtyMask = 0;
                return;
            }
            if (tileBuffer == null || tileBuffer.Length != tile * tile) tileBuffer = new Color32[tile * tile];
            bool uploaded = false;
            for (int i = 0; i < grid * grid; i++)
            {
                if ((dirtyMask & (1 << i)) == 0) continue;
                int col = i % grid;
                int row = i / grid;
                int x0 = col * tile;
                int y0 = row * tile;
                for (int y = 0; y < tile; y++)
                    Array.Copy(color, (y0 + y) * Atlas + x0, tileBuffer, y * tile, tile);
                ColorTexture.SetPixels32(x0, y0, tile, tile, tileBuffer);
                uploaded = true;
            }
            dirtyMask = 0;
            if (uploaded) ColorTexture.Apply(false, false);
        }

        public void Update()
        {
            if (!dirty) return;
            float now = Time.unscaledTime;
            if (now - lastUpload < 0.06f) return;
            bool settled = now - lastStamp > 0.14f;
            Flush(settled);
        }
    }
}
