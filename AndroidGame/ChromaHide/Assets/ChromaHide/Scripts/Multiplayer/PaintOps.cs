using System.Collections.Generic;
using UnityEngine;

namespace ChromaHide
{
    /// <summary>
    /// One logical paint mutation captured from a PaintSystem. Ops are deterministic:
    /// replaying the same sequence on any peer reproduces the same atlas, because the
    /// reset noise is seeded and strokes expand identically.
    /// </summary>
    public struct PaintMutation
    {
        public const byte ResetOp = 0;
        public const byte StampOp = 2;
        public const byte StrokeOp = 3;
        public const byte FillPartOp = 4;
        public const byte FillBodyOp = 5;

        public byte Kind;
        public string Part;
        public Vector2 A;
        public Vector2 B;
        public float AlphaMul;
        public Color32 Color;

        public static PaintMutation Reset()
        {
            return new PaintMutation { Kind = ResetOp };
        }

        public static PaintMutation Stamp(string part, Vector2 uv, float alphaMul)
        {
            return new PaintMutation { Kind = StampOp, Part = part, A = uv, AlphaMul = alphaMul };
        }

        public static PaintMutation Stroke(string part, Vector2 from, Vector2 to, float alphaMul)
        {
            return new PaintMutation { Kind = StrokeOp, Part = part, A = from, B = to, AlphaMul = alphaMul };
        }

        public static PaintMutation FillPart(string part, Color32 color)
        {
            return new PaintMutation { Kind = FillPartOp, Part = part, Color = color };
        }

        public static PaintMutation FillBody(Color32 color)
        {
            return new PaintMutation { Kind = FillBodyOp, Color = color };
        }
    }

    /// <summary>
    /// Compact binary encoding for paint op batches. UVs are atlas-normalized ushorts,
    /// parts are stable indices, brush state rides ahead of the first op that needs it.
    /// </summary>
    public static class PaintOps
    {
        public const byte OpReset = 0;
        public const byte OpBrush = 1;
        public const byte OpStamp = 2;
        public const byte OpStroke = 3;
        public const byte OpFillPart = 4;
        public const byte OpFillBody = 5;

        public static readonly string[] PartNames =
        {
            "head", "torso", "armL", "handL", "armR", "handR", "legL", "footL", "legR", "footR"
        };

        public static int PartIndex(string part)
        {
            for (int i = 0; i < PartNames.Length; i++)
                if (PartNames[i] == part) return i;
            return 1;
        }

        public class Writer
        {
            private readonly List<byte> buffer = new List<byte>(256);
            private readonly List<int> opStarts = new List<int>(64);
            private Color32 lastBrushColor;
            private byte lastSize;
            private byte lastOpacity;
            private byte lastRoughness;
            private byte lastMetalness;
            private bool brushWritten;

            public int Length => buffer.Count;
            public int OpCount => opStarts.Count;
            public byte[] Bytes => buffer.ToArray();

            public void Reset()
            {
                buffer.Clear();
                opStarts.Clear();
                brushWritten = false;
            }

            /// <summary>
            /// Splits the queued ops into whole-op batches no larger than maxBytes, preserving order
            /// so remote peers replay every stroke instead of the tail overflowing a single RPC.
            /// </summary>
            public void TakeBatches(int maxBytes, List<byte[]> output)
            {
                output.Clear();
                int count = opStarts.Count;
                int op = 0;
                while (op < count)
                {
                    int start = opStarts[op];
                    int next = op + 1;
                    // Track the end of the last included op, not just where the next op starts:
                    // measuring only start offsets let a chunk run up to 10 bytes over the limit
                    // and the oversized chunk was then dropped, losing whole strokes.
                    int end = next < count ? opStarts[next] : buffer.Count;
                    while (next < count)
                    {
                        int candidateEnd = next + 1 < count ? opStarts[next + 1] : buffer.Count;
                        if (candidateEnd - start > maxBytes) break;
                        end = candidateEnd;
                        next++;
                    }
                    if (end - start <= maxBytes)
                    {
                        byte[] chunk = new byte[end - start];
                        buffer.CopyTo(start, chunk, 0, chunk.Length);
                        output.Add(chunk);
                    }
                    op = next;
                }
                Reset();
            }

            private void Ushort(float v)
            {
                int q = Mathf.Clamp(Mathf.RoundToInt(v * 65535f), 0, 65535);
                buffer.Add((byte)(q & 0xff));
                buffer.Add((byte)((q >> 8) & 0xff));
            }

            /// <summary>
            /// Emits a brush-state op ahead of the mutation whenever the tuple changed,
            /// so the remote always applies ops with the same brush the owner used.
            /// </summary>
            public void WriteBrushIfChanged(PaintSystem paint)
            {
                Color32 c = MathX.ToColor32(paint.BrushColor);
                byte size = (byte)Mathf.Clamp(Mathf.RoundToInt(paint.BrushSize / 0.3f * 255f), 0, 255);
                byte opacity = (byte)Mathf.Clamp(Mathf.RoundToInt(paint.BrushOpacity * 255f), 0, 255);
                byte rough = (byte)Mathf.Clamp(Mathf.RoundToInt(paint.Roughness * 255f), 0, 255);
                byte metal = (byte)Mathf.Clamp(Mathf.RoundToInt(paint.Metalness * 255f), 0, 255);
                if (brushWritten && c.r == lastBrushColor.r && c.g == lastBrushColor.g && c.b == lastBrushColor.b &&
                    size == lastSize && opacity == lastOpacity && rough == lastRoughness && metal == lastMetalness)
                    return;
                lastBrushColor = c;
                lastSize = size;
                lastOpacity = opacity;
                lastRoughness = rough;
                lastMetalness = metal;
                brushWritten = true;
                opStarts.Add(buffer.Count);
                buffer.Add(OpBrush);
                buffer.Add(c.r);
                buffer.Add(c.g);
                buffer.Add(c.b);
                buffer.Add(size);
                buffer.Add(opacity);
                buffer.Add(rough);
                buffer.Add(metal);
            }

            public void WriteMutation(PaintMutation op)
            {
                opStarts.Add(buffer.Count);
                switch (op.Kind)
                {
                    case PaintMutation.ResetOp:
                        buffer.Add(OpReset);
                        break;
                    case PaintMutation.StampOp:
                        buffer.Add(OpStamp);
                        buffer.Add((byte)PartIndex(op.Part));
                        buffer.Add((byte)Mathf.Clamp(Mathf.RoundToInt(op.AlphaMul * 200f), 0, 255));
                        Ushort(op.A.x);
                        Ushort(op.A.y);
                        break;
                    case PaintMutation.StrokeOp:
                        buffer.Add(OpStroke);
                        buffer.Add((byte)PartIndex(op.Part));
                        buffer.Add((byte)Mathf.Clamp(Mathf.RoundToInt(op.AlphaMul * 200f), 0, 255));
                        Ushort(op.A.x);
                        Ushort(op.A.y);
                        Ushort(op.B.x);
                        Ushort(op.B.y);
                        break;
                    case PaintMutation.FillPartOp:
                        buffer.Add(OpFillPart);
                        buffer.Add((byte)PartIndex(op.Part));
                        buffer.Add(op.Color.r);
                        buffer.Add(op.Color.g);
                        buffer.Add(op.Color.b);
                        break;
                    case PaintMutation.FillBodyOp:
                        buffer.Add(OpFillBody);
                        buffer.Add(op.Color.r);
                        buffer.Add(op.Color.g);
                        buffer.Add(op.Color.b);
                        break;
                }
            }
        }

        /// <summary>
        /// Replays a batch into a paint system. Capture is muted so a replicated op never
        /// re-enters an outgoing stream. Returns false when the payload is malformed.
        /// </summary>
        public static bool Apply(byte[] data, PaintSystem paint)
        {
            if (data == null || paint == null) return false;
            paint.MuteCapture();
            try
            {
                int i = 0;
                while (i < data.Length)
                {
                    byte op = data[i++];
                    switch (op)
                    {
                        case OpBrush:
                        {
                            if (i + 7 > data.Length) return false;
                            paint.SetColor(new Color32(data[i], data[i + 1], data[i + 2], 255));
                            paint.SetBrushSize(data[i + 3] / 255f * 0.3f);
                            paint.SetOpacity(data[i + 4] / 255f);
                            paint.SetRoughness(data[i + 5] / 255f);
                            paint.SetMetalness(data[i + 6] / 255f);
                            i += 7;
                            break;
                        }
                        case OpReset:
                            paint.Reset();
                            break;
                        case OpStamp:
                        {
                            if (i + 6 > data.Length) return false;
                            string part = PartNames[Mathf.Clamp(data[i], 0, PartNames.Length - 1)];
                            float alpha = data[i + 1] / 200f;
                            float u = ReadUshort(data, i + 2);
                            float v = ReadUshort(data, i + 4);
                            paint.Stamp(part, new Vector2(u, v), alpha);
                            i += 6;
                            break;
                        }
                        case OpStroke:
                        {
                            if (i + 10 > data.Length) return false;
                            string part = PartNames[Mathf.Clamp(data[i], 0, PartNames.Length - 1)];
                            float alpha = data[i + 1] / 200f;
                            Vector2 from = new Vector2(ReadUshort(data, i + 2), ReadUshort(data, i + 4));
                            Vector2 to = new Vector2(ReadUshort(data, i + 6), ReadUshort(data, i + 8));
                            paint.Stroke(part, from, to, alpha);
                            i += 10;
                            break;
                        }
                        case OpFillPart:
                        {
                            if (i + 4 > data.Length) return false;
                            string part = PartNames[Mathf.Clamp(data[i], 0, PartNames.Length - 1)];
                            Color32 c = new Color32(data[i + 1], data[i + 2], data[i + 3], 255);
                            paint.FillPart(part, MathX.ToHex(MathX.FromColor32(c)));
                            i += 4;
                            break;
                        }
                        case OpFillBody:
                        {
                            if (i + 3 > data.Length) return false;
                            Color32 c = new Color32(data[i], data[i + 1], data[i + 2], 255);
                            paint.FillBody(MathX.ToHex(MathX.FromColor32(c)));
                            i += 3;
                            break;
                        }
                        default:
                            return false;
                    }
                }
                return true;
            }
            finally
            {
                paint.UnmuteCapture();
                // Let PaintSystem.Update throttle the atlas upload instead of pushing the whole
                // 1024² texture on every replicated batch.
                paint.MarkDirty();
            }
        }

        private static float ReadUshort(byte[] data, int i)
        {
            return (data[i] | (data[i + 1] << 8)) / 65535f;
        }
    }
}
