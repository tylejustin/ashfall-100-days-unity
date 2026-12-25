using System;
using System.Collections.Generic;

namespace Ashfall.Sim
{
    [Serializable]
    public struct SimVec2
    {
        public float x;
        public float z;

        public SimVec2(float x, float z)
        {
            this.x = x;
            this.z = z;
        }

        public float Length()
        {
            return (float)Math.Sqrt(x * x + z * z);
        }

        public override string ToString()
        {
            return "(" + x.ToString("0.00") + ", " + z.ToString("0.00") + ")";
        }
    }

    [Serializable]
    public struct SimVec3
    {
        public float x;
        public float y;
        public float z;

        public SimVec3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
    }

    [Serializable]
    public struct RgbColor
    {
        public float r;
        public float g;
        public float b;

        public RgbColor(float r, float g, float b)
        {
            this.r = r;
            this.g = g;
            this.b = b;
        }
    }

    public static class SimMath
    {
        private const string SeedChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static float Clamp(float v, float lo, float hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public static int ClampInt(int v, int lo, int hi)
        {
            if (v < lo) return lo;
            if (v > hi) return hi;
            return v;
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        public static float SmoothStep(float edge0, float edge1, float x)
        {
            float denom = edge1 - edge0;
            if (Math.Abs(denom) < 1e-6f) denom = 1e-6f;
            float t = Clamp((x - edge0) / denom, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        public static float Hypot(float dx, float dz)
        {
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public static float Hypot3(float dx, float dy, float dz)
        {
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        public static float Dist2D(float x1, float y1, float x2, float y2)
        {
            return Hypot(x1 - x2, y1 - y2);
        }

        public static uint HashSeed(string str)
        {
            uint h = 2166136261u;
            if (string.IsNullOrEmpty(str)) return h;
            for (int i = 0; i < str.Length; i++)
            {
                h ^= str[i];
                h = unchecked(h * 16777619u);
            }
            return h;
        }

        public static string MakeSeedCode()
        {
            var r = new Random(Guid.NewGuid().GetHashCode());
            char[] buf = new char[8];
            buf[0] = 'A';
            buf[1] = 'S';
            buf[2] = 'H';
            buf[3] = '-';
            for (int i = 4; i < 8; i++)
            {
                buf[i] = SeedChars[r.Next(SeedChars.Length)];
            }
            return new string(buf);
        }

        public static float FbmNoise(float x, float z, uint seed)
        {
            float s = (seed & 0xFFFFF) * 0.00137f;
            float v = 0f;
            v += (float)(Math.Sin(x * 0.14f + s) * Math.Cos(z * 0.16f - s * 0.7f)) * 0.52f;
            v += (float)Math.Sin(x * 0.31f - z * 0.24f + s * 1.9f) * 0.28f;
            v += (float)Math.Cos(x * 0.57f + z * 0.49f - s * 2.3f) * 0.13f;
            v += (float)Math.Sin((x + z) * 0.92f + s * 3.1f) * 0.07f;
            return v;
        }
    }

    /// <summary>
    /// Deterministic Mulberry32 PRNG matching the v3 JS simulation (src/sim/prng.js).
    /// </summary>
    public sealed class SimRng
    {
        public string SeedStr { get; private set; }
        private uint _state;

        public SimRng(string seedStr)
        {
            SeedStr = SanitizeSeed(seedStr);
            _state = SimMath.HashSeed(SeedStr);
        }

        private static string SanitizeSeed(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return SimMath.MakeSeedCode();
            string upper = raw.ToUpperInvariant();
            var chars = new List<char>(16);
            for (int i = 0; i < upper.Length && chars.Count < 16; i++)
            {
                char c = upper[i];
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-')
                {
                    chars.Add(c);
                }
            }
            return chars.Count > 0 ? new string(chars.ToArray()) : SimMath.MakeSeedCode();
        }

        public float Next()
        {
            unchecked
            {
                _state += 0x6D2B79F5u;
                uint t = _state;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return ((t ^ (t >> 14)) / 4294967296.0f);
            }
        }

        public float Range(float lo, float hi)
        {
            return lo + Next() * (hi - lo);
        }

        public int Int(int lo, int hi)
        {
            if (hi <= lo) return lo;
            return lo + (int)Math.Floor(Next() * (hi - lo + 1));
        }

        public T Pick<T>(IList<T> items)
        {
            if (items == null || items.Count == 0)
            {
                throw new ArgumentException("Cannot pick from an empty collection.");
            }
            int idx = (int)Math.Floor(Next() * items.Count);
            if (idx >= items.Count) idx = items.Count - 1;
            return items[idx];
        }

        public bool Chance(float p)
        {
            return Next() < p;
        }

        public List<T> Shuffle<T>(IList<T> source)
        {
            var copy = new List<T>(source);
            for (int i = copy.Count - 1; i > 0; i--)
            {
                int j = (int)Math.Floor(Next() * (i + 1));
                if (j > i) j = i;
                T tmp = copy[i];
                copy[i] = copy[j];
                copy[j] = tmp;
            }
            return copy;
        }
    }
}
