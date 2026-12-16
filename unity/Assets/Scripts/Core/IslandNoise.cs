using System;

namespace Untitled
{
    public sealed class IslandNoise
    {
        readonly uint seed;

        public IslandNoise(int seed)
        {
            this.seed = unchecked((uint)seed);
        }

        public static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        public static float Smooth(float a, float b, float value)
        {
            float t = Math.Max(0f, Math.Min(1f, (value - a) / (b - a)));
            return t * t * (3f - 2f * t);
        }

        float Hash(int x, int z)
        {
            unchecked
            {
                uint n = (uint)((x + 223) * 374761393 + (z + 987) * 668265263) + seed * 2654435761u;
                n = (n ^ (n >> 13)) * 1274126177u;
                return (n ^ (n >> 16)) / 4294967296f;
            }
        }

        public float Sample(float x, float z)
        {
            int a = (int)Math.Floor(x), b = (int)Math.Floor(z);
            float u = Smooth(0f, 1f, x - a), v = Smooth(0f, 1f, z - b);
            return Lerp(Lerp(Hash(a, b), Hash(a + 1, b), u),
                Lerp(Hash(a, b + 1), Hash(a + 1, b + 1), u), v);
        }

        public float Fbm(float x, float z, int octaves)
        {
            if (octaves < 1) throw new ArgumentOutOfRangeException("octaves");
            float sum = 0f, weight = 0f, amplitude = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Sample(x, z) * amplitude;
                weight += amplitude;
                amplitude *= 0.5f;
                x = x * 2.03f + 11.1f;
                z = z * 2.03f - 7.4f;
            }
            return sum / weight;
        }
    }
}
